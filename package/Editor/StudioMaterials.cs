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
        int layerDrag=-1;
        bool paletteExpanded;
        string materialName="My material";
        string MaterialDir=>Path.Combine(DataRoot,"Materials");
        void LayerHandle(Part p,int i,Rect r)
        {
            var e=Event.current;
            var thumb=new Rect(r.x+1,r.y+2,22,22);
            var icon=Thumb(20000+i,()=>{
                if(p.art.Valid)return Texture(p.art.pixels,p.art.size);
                if(p.classic)return Texture(new Loom(D).Tile(p.type==PartType.Base?56:p.type==PartType.Surface?46:0,0),D.size);
                var temp=Library.Preset(0);temp.size=16;
                temp.parts.RemoveAll(x=>x.type==p.type||x.type!=PartType.Surface&&x.type!=PartType.Base);
                var copy=JsonUtility.FromJson<Part>(JsonUtility.ToJson(p));copy.visible=true;
                if(p.type==PartType.Base)temp.parts.Insert(0,copy);else temp.parts.Add(copy);
                return Texture(new Loom(temp).Tile(p.type==PartType.Base?56:p.type==PartType.Surface?46:Connections.Index(124,0,0,0),0),16);
            });
            GUI.DrawTexture(thumb,icon);
            if(!p.classic&&!p.locked)EditorGUIUtility.AddCursorRect(thumb,MouseCursor.Pan);
            if(thumb.Contains(e.mousePosition))
            {
                hoverMessage=p.classic?"Classic source layer":p.locked?"Unlock to move":"Drag to reorder   ·   Right-click for settings";
                if(e.type==EventType.MouseDown&&e.button==0)
                {
                    active=i;browserLayer=-1;
                    if(!p.locked&&!p.classic)layerDrag=i;
                    e.Use();
                }
                if(e.type==EventType.ContextClick)
                {
                    var menu=new GenericMenu();
                    menu.AddItem(new GUIContent("Copy layer settings"),false,()=>settingsCopy=JsonUtility.ToJson(p));
                    menu.AddItem(new GUIContent("Lock"),p.locked,()=>{Undo.RegisterCompleteObjectUndo(draft,"Lock layer");p.locked=!p.locked;QueueSave();Repaint();});
                    menu.ShowAsContext();e.Use();
                }
            }
            if(layerDrag>=0&&r.Contains(e.mousePosition))Border(r,Honey,2);
        }
        void LayerDrop(float width,float height)
        {
            var e=Event.current;
            if(layerDrag<0)return;
            if(e.type==EventType.MouseDrag)Repaint();
            if(e.rawType!=EventType.MouseUp)return;
            int old=layerDrag;layerDrag=-1;
            int at=Mathf.FloorToInt(e.mousePosition.y/height);
            if(e.mousePosition.x<0||e.mousePosition.x>width||(uint)at>=D.parts.Count||(uint)old>=D.parts.Count||at==old)return;
            if(D.parts.Skip(Math.Min(at,old)).Take(Math.Abs(old-at)+1).Any(p=>p.classic||p.locked))
            {ShowNotification(new GUIContent("Locked and Classic layers stay in place"));return;}
            var p=D.parts[old];D.parts.RemoveAt(old);D.parts.Insert(at,p);active=at;browserLayer=-1;
            GUI.changed=true;Invalidate();
        }
        void PasteLayer(string json)
        {
            var copy=JsonUtility.FromJson<Part>(json);
            if(copy==null||copy.type!=P.type||copy.classic||P.locked||P.classic)throw new InvalidDataException("Choose an unlocked Studio layer of the same type.");
            var probe=CopyOf(D);probe.parts[active]=copy;probe.Accept();
            Undo.RegisterCompleteObjectUndo(draft,"Apply material");D.parts[active]=copy;browserLayer=-1;Invalidate();QueueSave();
        }
        void Materials(Part p)
        {
            if(p.classic)return;
            using(new EditorGUI.DisabledScope(p.locked))
            {
                if(p.type!=PartType.Corners)p.blend=(LayerBlend)EditorGUILayout.EnumPopup("Blend mode",p.blend);
                Row();if(Btn("Copy settings"))settingsCopy=JsonUtility.ToJson(p);
                using(new EditorGUI.DisabledScope(string.IsNullOrEmpty(settingsCopy)))if(Btn("Paste settings"))Run(()=>PasteLayer(settingsCopy));
                End();
                paletteExpanded=EditorGUILayout.Foldout(paletteExpanded,"Palette and material presets",true);
                if(paletteExpanded)
                {
                    Row();for(int i=0;i<6;i++)p.colors[i]=Pick(p.colors[i]);End();
                    InkHistory();
                    materialName=EditorGUILayout.TextField("Preset name",materialName);
                    Row();if(Btn("Save material"))Run(()=>{
                        Directory.CreateDirectory(MaterialDir);
                        var path=Path.Combine(MaterialDir,p.type+"-"+SafeName(materialName)+".json");
                        if(!File.Exists(path)||EditorUtility.DisplayDialog("Replace preset?",materialName,"Replace","Cancel"))File.WriteAllText(path,JsonUtility.ToJson(p));
                    });
                    if(Btn("Load material"))Run(()=>{
                        var menu=new GenericMenu();Directory.CreateDirectory(MaterialDir);
                        var files=Directory.GetFiles(MaterialDir,p.type+"-*.json");
                        foreach(var file in files)menu.AddItem(new GUIContent(Path.GetFileNameWithoutExtension(file)),false,()=>Run(()=>PasteLayer(File.ReadAllText(file))));
                        if(files.Length==0)menu.AddDisabledItem(new GUIContent("Save a "+p.type+" first"));
                        menu.ShowAsContext();
                    });End();
                }
            }
        }
    }
}
