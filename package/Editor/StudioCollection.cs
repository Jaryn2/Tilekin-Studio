using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;
namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        [Serializable] sealed class Entry
        {
            public string title,category,notes,state;
            public bool favorite;
            public List<Part> group;
        }
        [Serializable] sealed class Catalog {public List<Entry> entries=new List<Entry>();}
        static string CatalogPath=>Path.Combine(Path.GetDirectoryName(DraftPath),"Library.json");
        Catalog catalog;
        string category="General",query="",notes="",settingsCopy;
        bool starred,compareDiff;
        int savedIndex,groupEnd;
        readonly List<Blueprint> options=new List<Blueprint>();
        readonly List<Texture2D> miniatures=new List<Texture2D>();
        void WriteCatalog()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            var file=CatalogPath+".tmp";
            File.WriteAllText(file,JsonUtility.ToJson(catalog));
            if(File.Exists(CatalogPath))File.Replace(file,CatalogPath,CatalogPath+".bak");else File.Move(file,CatalogPath);
            ClearMiniatures();
        }
        void ClearMiniatures(){foreach(var t in miniatures)if(t)DestroyImmediate(t);miniatures.Clear();}
        void Thumbnail(int index,Blueprint design,int[] compare=null)
        {
            while(miniatures.Count<=index)miniatures.Add(null);
            if(!miniatures[index])
            {
                int n=design.size;var pixels=new Loom(design).Tile(cell,0);
                if(compare!=null && compare.Length==pixels.Length)
                    for(int i=0;i<pixels.Length;i++)if(pixels[i]!=compare[i])pixels[i]=0xff5375;
                miniatures[index]=Texture(pixels,n);
            }
            GUI.DrawTexture(GUILayoutUtility.GetRect(1,86,GUILayout.ExpandWidth(true)),miniatures[index],ScaleMode.ScaleToFit);
        }
        static Blueprint CopyOf(Blueprint d)=>JsonUtility.FromJson<Blueprint>(JsonUtility.ToJson(d));
        internal static Blueprint Suggest(Blueprint source,int flags,int seed)
        {
            var d=CopyOf(source);var rng=new System.Random(seed);
            foreach(var p in d.parts)
            {
                if(p.locked)continue;
                if((flags&1)!=0)p.seed=rng.Next(100000);
                if((flags&2)!=0 && !p.lockColor)p.hue=rng.Next(-36,37);
                if((flags&4)!=0){p.roughness=rng.Next(70);p.density=rng.Next(15,80);}
                if((flags&8)!=0){p.width=rng.Next(1,5);p.radius=rng.Next(1,5);}
                if((flags&16)!=0 && !p.lockColor)p.brightness=rng.Next(-20,21);
            }
            return d;
        }
        void CollectionPanel()
        {
            if(Btn("Reopen automatic history"))ShowHistory();
            if(catalog==null)
            {
                catalog=new Catalog();
                if(File.Exists(CatalogPath))Run(()=>catalog=JsonUtility.FromJson<Catalog>(File.ReadAllText(CatalogPath))??new Catalog());
            }
            if(Section("Design snapshots"))
            {
                category = Explain("Category", category, EditorGUILayout.TextField("Category",category));
                notes = Explain("Notes", notes, EditorGUILayout.TextField("Notes",notes));
                active = Explain("First layer", active, Choose("First layer",active,LayerNames()));
                groupEnd = Explain("Last layer", groupEnd, Slide("Last layer",Mathf.Max(active,groupEnd),active,D.parts.Count-1));
                Row();if(Btn("Save snapshot"))Run(()=>{
                    catalog.entries.Insert(0,new Entry{title=D.title,category=category,notes=notes,state=JsonUtility.ToJson(AdvancedSnapshot())});
                    savedIndex=0;WriteCatalog();
                });
                if(Btn("Save group"))Run(()=>{
                    var list=CopyOf(D).parts.GetRange(active,groupEnd-active+1);
                    if(list.Any(p=>p.classic))throw new InvalidOperationException("Save Classic layers together as a snapshot.");
                    catalog.entries.Insert(0,new Entry{title=D.title+" • group",category=category,notes=notes,group=list});
                    savedIndex=0;WriteCatalog();
                });End();
                Row();if(Btn("Copy layer settings"))settingsCopy=JsonUtility.ToJson(P);
                using(new EditorGUI.DisabledScope(settingsCopy==null||P.locked||P.classic))
                    if(Btn("Paste settings"))
                    {
                        var copy=JsonUtility.FromJson<Part>(settingsCopy);
                        if(copy.type==P.type&&!copy.classic){copy.art=P.art;copy.mask=P.mask;D.parts[active]=copy;}
                        else ShowNotification(new GUIContent("Choose a matching Studio layer"));
                    }
                End();
                if(Btn("Import library entry"))Run(()=>{
                    var path=EditorUtility.OpenFilePanel("Open Tilekin library entry","","json");
                    if(path.Length==0)return;
                    var entry=JsonUtility.FromJson<Entry>(File.ReadAllText(path));
                    if(entry==null || string.IsNullOrEmpty(entry.title))throw new InvalidDataException("Choose a Tilekin library entry.");
                    if(!string.IsNullOrEmpty(entry.state))
                    {
                        var state=JsonUtility.FromJson<WorkspaceState>(entry.state);
                        if(state?.format!=1 || !state.hasStudio || string.IsNullOrEmpty(state.studio))throw new InvalidDataException("Invalid snapshot.");
                        var temp=CreateInstance<StudioDesign>();
                        try {EditorJsonUtility.FromJsonOverwrite(state.studio,temp);temp.design.Accept();if(temp.map?.paint?.Length!=108)throw new InvalidDataException("Invalid map.");}
                        finally {DestroyImmediate(temp);}
                    }
                    else
                    {
                        if(entry.group==null||entry.group.Count==0||entry.group.Any(p=>p==null||p.classic))throw new InvalidDataException("Invalid layer group.");
                        var probe=CopyOf(D);probe.parts.AddRange(entry.group);probe.Accept();
                    }
                    catalog.entries.Insert(0,entry);savedIndex=0;query="";starred=false;WriteCatalog();
                });
            }
            if(Section("Saved designs"))
            {
                query = Explain("Search", query, EditorGUILayout.TextField("Search",query));
                starred = Explain("Favorites only", starred, Toggle("Favorites only",starred));
                var list=catalog.entries.Where(e=>(!starred||e.favorite)&&(e.title+" "+e.category+" "+e.notes).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
                if(list.Length>0)
                {
                    savedIndex = Explain("Saved", savedIndex, Choose("Saved",Mathf.Clamp(savedIndex,0,list.Length-1),list.Select((e,i)=>(i+1)+"   "+(e.favorite?"★ ":"")+e.category+" • "+e.title).ToArray()));
                    var e=list[savedIndex];Note(e.notes);
                    Row();if(Btn(e.favorite?"Unstar":"Favorite")){e.favorite=!e.favorite;Run(WriteCatalog);}
                    if(Btn("Retag")){e.category=category;e.notes=notes;Run(WriteCatalog);}
                    if(Btn("Remove")&&EditorUtility.DisplayDialog("Remove entry?",e.title,"Remove","Keep")){catalog.entries.Remove(e);Run(WriteCatalog);}End();
                    if(Btn("Export selected entry"))Run(()=>{
                        var path=EditorUtility.SaveFilePanel("Save entry","",SafeName(e.title)+".tilekin","json");
                        if(path.Length>0)File.WriteAllText(path,JsonUtility.ToJson(e,true));
                    });
                    if(!string.IsNullOrEmpty(e.state))
                    {
                        cell = Explain("Compare tile", cell, Slide("Compare tile",cell,0,63));compareDiff = Explain("Mark changes", compareDiff, Toggle("Mark changes",compareDiff));
                        if(GUI.changed)ClearMiniatures();
                        var state=JsonUtility.FromJson<WorkspaceState>(e.state);
                        if(miniatures.Count<2 || !miniatures[0] || !miniatures[1])
                        {
                            var temp=CreateInstance<StudioDesign>();
                            try
                            {
                                EditorJsonUtility.FromJsonOverwrite(state.studio,temp);
                                Row();Thumbnail(0,temp.design);Thumbnail(1,D,compareDiff?new Loom(temp.design).Tile(cell,0):null);End();
                            }
                            finally{DestroyImmediate(temp);}
                        }
                        else{Row();Thumbnail(0,D);Thumbnail(1,D);End();}
                        Note("Saved on the left, current on the right. Pink marks changed pixels at the same resolution.");
                        if(Btn("Restore snapshot"))Run(()=>{ArchiveAdvanced();ApplySnapshot(state);selected=false;paintDirty=true;options.Clear();Jump(11);});
                    }
                    else if(e.group!=null && Btn("Insert group"))foreach(var p in e.group)D.parts.Add(JsonUtility.FromJson<Part>(JsonUtility.ToJson(p)));
                }
            }
            if(Section("Compare variations",false))
            {
                rollFields = Explain("Change", rollFields, EditorGUILayout.MaskField("Change",rollFields,new[]{"Seeds","Hue","Texture","Shape","Brightness"}));
                patchSeed = Explain("Roll seed", patchSeed, EditorGUILayout.IntField("Roll seed",patchSeed));
                if(Btn("Compare three variations"))
                {
                    options.Clear();ClearMiniatures();
                    for(int i=0;i<3;i++)options.Add(Suggest(D,rollFields,patchSeed++));
                }
                if(options.Count!=0)
                {
                    Row();for(int i=0;i<options.Count;i++)Thumbnail(2+i,options[i]);End();
                    Row();for(int i=0;i<options.Count;i++)if(Btn("Use "+(i+1))){ArchiveAdvanced();draft.design=CopyOf(options[i]);ResetPanels();break;}End();
                }
            }
        }
    }
}
