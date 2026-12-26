using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        string filterFolder="";
        string RecordProperty(string id,string field)=>Pref("record."+field+"."+id);
        string Property(string id,string field)=>EditorPrefs.GetString(RecordProperty(id,field),"");
        string RecordSearch(string id)=>RecordLabel(id)+" "+Property(id,"tags")+" "+Property(id,"folder");
        void RecordDetails(string id)
        {
            if(projectMode!=3)
            {
                foreach(var field in new[]{"folder","tags"})
                {
                    string current=Property(id,field);
                    string next=EditorGUILayout.DelayedTextField(field=="folder"?"Folder":"Tags",current);
                    if(current!=next){EditorPrefs.SetString(RecordProperty(id,field),next.Trim());RefreshProjects();GUIUtility.ExitGUI();}
                }
                Note("Folders and tags organize this browser locally. Search by name or tag.");
            }
            if(!id.StartsWith("Assets/")||AssetDatabase.LoadAssetAtPath<StudioDesign>(id))
                if(Btn("Compare with draft")){Run(()=>CompareRecord(id));GUIUtility.ExitGUI();}
        }
        void RecordFolders()
        {
            if(projectMode==3)return;
            var names=folderList.ToList();
            if(names.Count==0)return;
            names.Insert(0,"All folders");
            int selected=filterFolder==""?0:names.IndexOf(filterFolder);
            int pick=Choose("Show",selected,names.ToArray());
            if(pick!=selected){filterFolder=pick==0?"":names[pick];RefreshProjects();GUIUtility.ExitGUI();}
        }
        string PortableJson()
        {
            var state=AdvancedSnapshot();
            // Artwork, drawing layers and imports are inline. Leave Unity object
            // references as GUIDs and never resolve instance IDs in another project.
            var temp=Instantiate(draft);
            try
            {
                temp.physicsMaterial=null;temp.stepSound=null;temp.particles=null;temp.prop=null;
                state.studio=EditorJsonUtility.ToJson(temp);state.hasStudio=true;
                return JsonUtility.ToJson(state);
            }
            finally{DestroyImmediate(temp);}
        }
        void SavePortable()
        {
            string path=EditorUtility.SaveFilePanel("Save portable project","",TilesetExport.SafeName(D.title),"tilekinproject");
            if(path=="")return;
            File.WriteAllText(path,PortableJson());
            ShowNotification(new GUIContent("Project and embedded artwork saved"));
        }
        void OpenPortable()
        {
            var path=EditorUtility.OpenFilePanel("Open portable project","","tilekinproject");
            if(path==""||!ConfirmCanvas())return;
            ReadPortable(File.ReadAllText(path));
        }
        void ReadPortable(string json)
        {
            var state=JsonUtility.FromJson<WorkspaceState>(json);
            if(state?.format!=1||!state.hasStudio||string.IsNullOrEmpty(state.studio))throw new InvalidDataException("Choose a Tilekin project file.");
            var old=AdvancedSnapshot();Checkpoint("Before portable project");
            Undo.RegisterCompleteObjectUndo(draft,"Open portable project");
            try{ApplySnapshot(state);}
            catch{ApplySnapshot(old);throw;}
            originals.Clear();paintDirty=true;BackToDesign();ResumeAdvanced();SaveWorkspace();
        }
    }
}
