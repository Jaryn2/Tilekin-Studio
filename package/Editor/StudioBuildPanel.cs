using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        bool unityBatch, styleBatch;
        int batchMode, variants = 6;
        bool ConfirmAppliedArt()=>!unsavedCanvas||!HasCanvas||Application.isBatchMode||EditorUtility.DisplayDialog(
            "Drawing hasn’t been applied","This file will only include applied artwork. Go back and apply your changes in Pixels, or save a portable project to keep the unfinished drawing.","Continue without changes","Go back");
        void SaveDesign()
        {
            if(!ConfirmAppliedArt())return;
            var path = EditorUtility.SaveFilePanelInProject("Save Studio design", SafeName(D.title) + " Design", "asset", "Keep an editable copy");
            if (path.Length == 0) return;
            var copy = Instantiate(draft); copy.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(path)); AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(copy);
        }
        void Share()
        {
            if(!ConfirmAppliedArt())return;
            var path = EditorUtility.SaveFilePanel("Share design", "", SafeName(D.title), "json");
            if (path.Length == 0) return;
            File.WriteAllText(path, JsonUtility.ToJson(new Bundle { blueprint = D, map = draft.map }, true));
        }
        [Serializable] class Bundle { public Blueprint blueprint; public Patch map; }
        void ImportDesign()
        {
            var path = EditorUtility.OpenFilePanel("Load design", "", "json"); if (path.Length == 0) return;
            var bundle = JsonUtility.FromJson<Bundle>(File.ReadAllText(path));
            if (bundle?.blueprint == null || bundle.map?.paint?.Length != 108) throw new InvalidDataException("Choose a shared Studio design.");
            bundle.blueprint.Accept();
            if (hasDraft && !EditorUtility.DisplayDialog("Open shared design?", "This replaces your Advanced and Guided draft. Classic stays unchanged.", "Open", "Cancel")) return;
            Checkpoint("Before import");
            Undo.RegisterCompleteObjectUndo(draft, "Open shared design");
            draft.design = bundle.blueprint; draft.map = bundle.map; ClearSceneLinks(); ResetPanels(); EnterGuide();
        }
        void SavePng()
        {
            if(!ConfirmAppliedArt())return;
            string path = EditorUtility.SaveFilePanel("Export sheet", "", SafeName(D.title), "png");
            if (path.Length > 0) { File.WriteAllBytes(path, StudioPng(D,Layout)); if ((FileUtil.GetProjectRelativePath(path) ?? "").StartsWith("Assets/")) AssetDatabase.Refresh(); }
        }
        static string Parent()
        {
            string path = EditorUtility.OpenFolderPanel("Select a folder under Assets", Application.dataPath, "");
            if (string.IsNullOrEmpty(path)) return null;
            string parent = path == Application.dataPath ? "Assets" : FileUtil.GetProjectRelativePath(path);
            if (string.IsNullOrEmpty(parent) || !AssetDatabase.IsValidFolder(parent)) throw new IOException("Choose a project folder under Assets.");
            return parent;
        }
        void Build()
        {
            if(!ConfirmAppliedArt())return;
            string parent = Parent(); if (parent == null) return;
            try
            {
                EditorUtility.DisplayProgressBar("Tilekin", "Generating sprites and brush assets", .3f);
                string result = BuildChecked(draft,parent,Layout,null,Progress);
                Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(result);
                EditorGUIUtility.PingObject(Selection.activeObject);
                ShowNotification(new GUIContent("Built " + result));
            }
            finally { EditorUtility.ClearProgressBar(); }
        }
        void Output()
        {
            Row();DeskButton("Test rules",RuleDesk);DeskButton("Export preview",Publish);End();
            Title("Unity settings");
            StudioRulePanel();
            D.ppu = Mathf.Clamp(EditorGUILayout.IntField("Pixels per unit", D.ppu), 0, 4096);
            Note("Zero sets the PPU to " + D.size + " for a one-unit tile.");
            D.footstep = EditorGUILayout.TextField("Footstep", D.footstep);
            D.movement = EditorGUILayout.Slider("Speed factor", D.movement, 0, 3);
            D.collision = (Collision)EditorGUILayout.EnumPopup("Collision", D.collision);
            draft.physicsMaterial = (PhysicsMaterial2D)EditorGUILayout.ObjectField("Physics 2D", draft.physicsMaterial, typeof(PhysicsMaterial2D), false);
            if (D.collision == Collision.Polygon)
            {
                Title("Sprite polygon");
                Note("Vertices use 0–1 coordinates from the bottom left. Walk the perimeter in order.");
                Row(); if (Btn("Diamond")) D.polygon = new float[] { 0, .5f, .5f, .25f, 1, .5f, .5f, .75f };
                if (Btn("Platform")) D.polygon = new float[] { 0, .8f, 1, .8f, 1, 1, 0, 1 };
                if (Btn("Box")) D.polygon = new float[] { 0, 0, 1, 0, 1, 1, 0, 1 }; End();
                for (int i = 0; i < D.polygon.Length; i += 2)
                {
                    Row(); GUILayout.Label((i / 2 + 1).ToString(), Width(20));
                    for (int j = i; j <= i + 1; j++) D.polygon[j] = Mathf.Clamp01(EditorGUILayout.FloatField(D.polygon[j], Width(118)));
                    End();
                }
                Row(); if (Btn("Add vertex") && D.polygon.Length < 32)
                {
                    int n = D.polygon.Length; Array.Resize(ref D.polygon, n + 2);
                    D.polygon[n] = (D.polygon[n - 2] + D.polygon[0]) / 2; D.polygon[n + 1] = (D.polygon[n - 1] + D.polygon[1]) / 2;
                }
                if (Btn("Remove last") && D.polygon.Length > 6) Array.Resize(ref D.polygon, D.polygon.Length - 2); End();
            }
            Title("Export");
            SheetPicker(GUILayoutUtility.GetRect(1,24,GUILayout.ExpandWidth(true)));
            if(Btn("Add to Tile Palette",Height(30))) PaletteMenu(false);
            Note((Layout.Columns * D.size) + " × " + (8 * D.size * D.Frames) + " sheet. Unity sets include brushes, optional Rule Tile, animated tile when applicable, palette, sample and design.");
            if (Btn("Build Unity set", Height(30))) Run(Build);
            Title("Batch builder");
            batchMode = EditorGUILayout.Popup(batchMode, new[] { "Biome kit   /   37 sets", "Seed variations", "All 104 starting sets", "Selected Studio assets" });
            if (batchMode == 0) Note(Library.Biomes[D.biome] + " · 12 grass, 8 soil, 6 stone, water, path, cliffs, trees and plants. Uses biome defaults and your resolution.");
            if (batchMode == 1) variants = Slide("Count", variants, 2, 32);
            if (batchMode == 0 || batchMode == 2) styleBatch = Toggle("Use style", styleBatch);
            unityBatch = Toggle("Unity assets", unityBatch);
            Note(unityBatch ? "One folder per set. A full biome adds a combined palette and four-layer map. Large batches can take several minutes." : "Exports PNGs and editable JSON to a new folder.");
            if (Btn("Build batch", Height(28))) Run(Batch);
            Note("Share JSON includes the map, palettes and component library. Assign project-specific PhysicsMaterial2D assets again after import.");
        }
        void Batch()
        {
            var assets = Selection.objects.OfType<StudioDesign>().ToArray();
            int count = batchMode == 0 ? 37 : batchMode == 1 ? variants : batchMode == 2 ? 104 : assets.Length;
            if (count == 0) throw new ArgumentException("Select Studio Design assets in the Project window.");
            string parent = unityBatch ? Parent() : EditorUtility.OpenFolderPanel("Choose batch folder", "", "");
            if (string.IsNullOrEmpty(parent)) return;
            string dir;
            if (unityBatch) dir = Folder(parent, "Tilekin Batch");
            else
            {
                dir = Path.Combine(parent, "Tilekin " + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                while (Directory.Exists(dir)) dir += " copy"; Directory.CreateDirectory(dir);
            }
            var temp = CreateInstance<StudioDesign>(); temp.hideFlags = HideFlags.HideAndDontSave;
            int done = 0; var kit = new System.Collections.Generic.List<TerrainBrush>();
            try
            {
                for (int i = 0; i < count; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Tilekin batch", "Set " + (i + 1) + " of " + count, i / (float)count)) break;
                    var asset = batchMode == 3 ? assets[i] : temp;
                    if (batchMode != 3)
                    {
                        var bp = batchMode == 0 ? Library.Kit(D.biome, i) : batchMode == 1 ? JsonUtility.FromJson<Blueprint>(JsonUtility.ToJson(D)) : Library.Preset(i);
                        if(batchMode!=1)bp.rules=D.rules.Copy();
                        if (batchMode == 1) { bp.seed += i; bp.title += " " + i; }
                        if (styleBatch && (batchMode == 2 || (batchMode == 0 && i < 29)))
                            bp.look = JsonUtility.FromJson<ArtDirection>(JsonUtility.ToJson(D.look));
                        bp.size = D.size; asset.design = bp; asset.physicsMaterial = draft.physicsMaterial;
                        if (batchMode == 1) asset.map = draft.map; else { asset.map = new Patch(); asset.map.Reset(bp.road ? 1 : 0); }
                    }
                    if (unityBatch)
                    {
                        string path = StudioBuild(asset, dir,Layout);
                        if (batchMode == 0) kit.Add(AssetDatabase.LoadAssetAtPath<TerrainBrush>(path + "/" + Path.GetFileName(path) + " Brush.asset"));
                    }
                    else
                    {
                        string path = Path.Combine(dir, i.ToString("000") + " " + SafeName(asset.design.title));
                        File.WriteAllBytes(path + ".png", StudioPng(asset.design,Layout));
                        File.WriteAllText(path + ".json", JsonUtility.ToJson(new Bundle { blueprint = asset.design, map = asset.map }));
                    }
                    done++;
                }
                if (kit.Count == 37) AssembleBiome(dir, D.biome, kit);
            }
            finally { DestroyImmediate(temp); EditorUtility.ClearProgressBar(); }
            if (unityBatch) EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(dir));
            ShowNotification(new GUIContent("Built " + done + " sets")); Debug.Log("Tilekin batch saved to " + dir);
        }
    }
}
