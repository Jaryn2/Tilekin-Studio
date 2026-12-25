using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        static string HistoryFolder => Path.Combine(Path.GetDirectoryName(DraftPath), "History");

        // Classic stays editable. A repeated handoff of the same source resumes the
        // Advanced work instead of resetting new layers or unapplied pixels.
        static bool SameClassicSource(string saved,string current)
        {
            if(saved==current)return true;
            if(string.IsNullOrEmpty(saved)||saved.Contains("\"rules\""))return false;
            // Normalize 5.1 and earlier origins before deciding whether to
            // resume a handoff. A newly added default field is not a new edit.
            var old=CreateInstance<TilesetDesign>();
            try
            {
                JsonUtility.FromJsonOverwrite(saved,old);
                old.recipe.rules??=new RuleSettings();
                return JsonUtility.ToJson(old)==current;
            }
            catch(ArgumentException){return false;}
            finally{DestroyImmediate(old);}
        }

        internal void ContinueClassic() => Run(() =>
        {
            var source = classic.Draft;
            string origin = JsonUtility.ToJson(source);
            if (hasDraft && D.parts[0].classic && SameClassicSource(D.classicOrigin,origin))
            {
                ResumeAdvanced();
                return;
            }

            var next = ClassicTransfer.Create(source.recipe,source.title);
            next.classicOrigin = origin;
            var map = new Patch { paint = (bool[])source.patch.paint.Clone() };
            bool archived = hasDraft;
            ArchiveAdvanced();
            Undo.RegisterCompleteObjectUndo(draft,"Continue in Advanced");
            draft.design = next;
            draft.physicsMaterial = null;
            draft.map = map;
            ResetPanels();
            keepStyle = false; paused = false; view = shelf = shelfPage = guidedPage = 0;
            ResumeAdvanced();
            FocusLayer(1);
            SaveWorkspace();
            if (archived) ShowNotification(new GUIContent("Previous draft saved in Home → Projects → History"));
        });

        void ArchiveAdvanced()
        {
            if (!hasDraft) return;
            Directory.CreateDirectory(HistoryFolder);
            var title = SafeName(D.title);
            var file = Path.Combine(HistoryFolder, DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss-fff") + "  " + title + ".json");
            // Finish writing before replacing the active draft. A failed write
            // leaves the current work in memory and cancels the transfer.
            using (var stream = File.Open(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using (var writer = new StreamWriter(stream))
                writer.Write(JsonUtility.ToJson(AdvancedSnapshot()));
        }

        void ShowHistory()
        {
            var menu = new GenericMenu();
            var files = Directory.Exists(HistoryFolder) ? Directory.GetFiles(HistoryFolder,"*.json") : Array.Empty<string>();
            if (files.Length==0)
                menu.AddDisabledItem(new GUIContent("Earlier Advanced drafts appear here after a transfer"));
            foreach (var path in files.OrderByDescending(f=>f))
            {
                string label = Path.GetFileNameWithoutExtension(path);
                menu.AddItem(new GUIContent(label),false,()=>Run(()=>RestoreAdvanced(path)));
            }
            menu.ShowAsContext();
        }

        void RestoreAdvanced(string path)
        {
            var state = JsonUtility.FromJson<WorkspaceState>(File.ReadAllText(path));
            if (state?.format!=1 || !state.hasStudio || string.IsNullOrEmpty(state.studio))
                throw new InvalidDataException("This draft could not be read.");
            var previous=AdvancedSnapshot();
            ArchiveAdvanced();
            Undo.RegisterCompleteObjectUndo(draft,"Restore Advanced draft");
            try { ApplySnapshot(state); }
            catch { ApplySnapshot(previous); throw; }
            browserLayer=-1; rightScroll=centerScroll=Vector2.zero;
            selected=false; paintDirty=true; sourceRevision++;
            ResumeAdvanced();
            SaveWorkspace();
        }

        void ClassicMaterials(Part p)
        {
            Title("Classic materials");
            using (new EditorGUI.DisabledScope(p.locked))
            {
                var area=GUILayoutUtility.GetRect(1,78,GUILayout.ExpandWidth(true));
                float width=(area.width+3)/12;
                for (int i=0;i<Recipe.Surfaces.Length;i++)
                {
                    int key=60000+i;
                    if (!tiles.TryGetValue(key,out var icon))
                        tiles[key]=icon=Texture(new PixelForge(new Recipe {surface=i,decorate=false}).Tile(46,0),16);
                    var box=new Rect(area.x+i%12*width,area.y+i/12*39,width-3,36);
                    if (Thumbnail(box,icon,Recipe.Surfaces[i],i==p.choice)) ApplyVariant(p,i);
                }
            }
        }

        void ClassicSettings(Part p,string[] options)
        {
            Title("Classic source");
            using (new EditorGUI.DisabledScope(p.locked))
            {
                ApplyVariant(p,Choose("Variant",p.choice,options));
                if (p.type==PartType.Edge)
                {
                    p.width=Slide("Edge width",p.width,1,5);
                    p.roughness=Slide("Roughness",p.roughness,0,100);
                }
                if (p.type==PartType.Decoration) p.density=Slide("Accents %",p.density,0,100);
            }
            Note("Your four Classic layers keep their original colors and pixel grid. Use + Add for extra layers, Style for patterns or Pixels to retouch a tile.");
            if (Btn("Edit layer colors")) { GoTab(1); gradeAll=false; }
        }
    }
}
