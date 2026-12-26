using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tilekin.Editor
{
    [Serializable]
    internal sealed class WorkspaceState
    {
        public int format; public string[] references; public DrawingStack inks;
        public bool workshop,unapplied;
        public int workPage,link,priorTab,selectedFrame;
        public bool hasClassic, hasStudio, classicGrid, classicPaused, grid, paused, keepStyle;
        public int classicLayer, classicView, layer, tab, view, cell, shelf, page, step, stylePage;
        public string classic, studio;
        public Bitmap canvas;
        public Season season;
        public LightPhase light;
    }

    public sealed partial class StudioWindow
    {
        [SerializeField] ClassicPane classic = new ClassicPane();
        [SerializeField] bool classicMode, classicStarted, creating;
        double saveAt;
        string lastSnapshot, saveNotice;
        static string DraftPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../UserSettings/Tilekin/Workspace.json"));

        // One checkpoint for both editors. No assets or files under Packages are modified.
        void QueueSave() => saveAt = EditorApplication.timeSinceStartup + .8;
        void OnLostFocus() => SaveWorkspace();

        WorkspaceState AdvancedSnapshot()
        {
            return new WorkspaceState
            {
                format=1, references=References(draft), inks=drawing, workshop=workshop, workPage=workPage, priorTab=priorTab, selectedFrame=frame, link=link, hasStudio=hasDraft, hasClassic=classicStarted, layer=active, tab=tab,
                view=view, grid=grid, paused=paused, cell=cell, shelf=shelf, page=shelfPage,
                step=guidedPage, unapplied=unsavedCanvas, canvas=canvas, keepStyle=keepStyle, stylePage=stylePage,
                season=season, light=light, studio=EditorJsonUtility.ToJson(draft)
            };
        }

        void ApplySnapshot(WorkspaceState state)
        {
            EditorJsonUtility.FromJsonOverwrite(state.studio,draft);
            if (draft.map?.paint?.Length != 108 || D?.parts == null || D.parts.Count==0)
                throw new InvalidDataException("Invalid Advanced draft.");
            D.Accept();Relink(draft,state.references);
            lastFieldDesign=null;ResetDrawing();drawing=state.inks??new DrawingStack();
            if(drawing.layers==null||drawing.opacity==null||drawing.layers.Count!=drawing.opacity.Count||
                drawing.layers.Count>12||drawing.layers.Count>0&&((uint)drawing.active>=drawing.layers.Count||
                drawing.layers.Exists(t=>t==null||!t.Valid||t.size!=state.canvas?.size)))throw new InvalidDataException("Damaged drawing layers.");
            testMap=null;mapUndo.Clear();
            draft.hideFlags=HideFlags.HideAndDontSave;
            priorTab=Mathf.Clamp(state.priorTab,0,6);
            hasDraft=state.hasStudio; workshop=state.workshop;workPage=Mathf.Clamp(state.workPage,0,11);link=Mathf.Clamp(state.link,0,11);
            active=Mathf.Clamp(state.layer,0,D.parts.Count-1); tab=Mathf.Clamp(state.tab,0,6);
            view=Mathf.Clamp(state.view,0,2); grid=state.grid; paused=state.paused;
            frame=Mathf.Clamp(state.selectedFrame,0,D.Frames-1);
            cell=Mathf.Clamp(state.cell,0,63); shelf=Mathf.Clamp(state.shelf,0,2);
            shelfPage=Mathf.Clamp(state.page,0,2); guidedPage=Mathf.Clamp(state.step,0,3);
            unsavedCanvas=state.unapplied;
            canvas=state.canvas?.Valid==true ? state.canvas : null;
            keepStyle=state.keepStyle; stylePage=Mathf.Clamp(state.stylePage,0,2);
            season=state.season; light=state.light; stackScroll.y=Math.Max(0,active-1)*LayerHeight;
        }

        void SaveWorkspace()
        {
            saveAt = 0;
            if (!draft || classic?.Draft == null || (!hasDraft && !classicStarted)) return;
            try
            {
                var state = AdvancedSnapshot();
                classic.WriteState(state);
                string json=JsonUtility.ToJson(state);
                if (json == lastSnapshot && File.Exists(DraftPath)) return;
                string path=DraftPath, temp=path+".tmp";
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(temp,json);
                if (File.Exists(path)) File.Replace(temp,path,path+".bak");
                else File.Move(temp,path);
                lastSnapshot=json; saveNotice=null;RotateBackup(json);SaveLessonResume();
                SessionState.EraseString(SessionKey);
                SessionState.EraseString("Tilekin.draft.v1");
            }
            catch (Exception e)
            {
                if (saveNotice == null) Debug.LogWarning("Tilekin could not autosave. Save a design in Assets. " + e.Message);
                saveNotice="Autosave unavailable. Use Save in each editor before closing.";
                ShowNotification(new GUIContent(saveNotice));
            }
        }

        void RestoreWorkspace()
        {
            var path=DraftPath;
            foreach (string file in RecoveryPaths())
            {
                if (!File.Exists(file)) continue;
                try
                {
                    var json=File.ReadAllText(file);
                    var state=JsonUtility.FromJson<WorkspaceState>(json);
                    if (state?.format!=1 || string.IsNullOrEmpty(state.classic) || string.IsNullOrEmpty(state.studio))
                        throw new InvalidDataException("Incomplete checkpoint.");
                    ApplySnapshot(state);
                    classic.ReadState(state);
                    classicStarted=state.hasClassic;
                    if (file==path) lastSnapshot=json;
                    else saveNotice="Recovered the previous autosave. Save a design to keep a copy.";
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Tilekin could not read " + file + ". " + e.Message);
                    draft.design=Library.Preset(0); draft.map=new Patch(); draft.physicsMaterial=null;
                    classic.Draft.recipe=Recipe.Preset(0); classic.Draft.patch=new Patch();
                    saveNotice="Draft recovery failed. Check UserSettings/Tilekin for a backup.";
                    try { File.Move(file,file+"."+DateTime.UtcNow.Ticks+".invalid"); }
                    catch (IOException) { /* Retain unreadable files in place. */ }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
    }
}
