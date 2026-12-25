using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        string filter = "";
        int page;
        int browserLayer = -1;
        Texture2D Sample(PartType type, int choice)
        {
            int key = 2000 + ((int)type * 1000) + choice;
            if (tiles.TryGetValue(key, out var result)) return result;
            var bp = Library.Preset(0); bp.animate = false; bp.size = 32;
            if (type == PartType.Decoration)
            {
                bp.parts.Clear(); var part = Library.New(type, choice); part.density = 100; part.scale = 92;
                part.placement = Placement.Center; part.variation = 0; bp.parts.Add(part);
            }
            else if (type == PartType.Wall)
            {
                bp.view=View.Platformer;
                bp.parts.RemoveAll(p=>p.type!=PartType.Surface);
                var wall=Library.New(PartType.Wall,choice);
                wall.width=8; bp.parts.Add(wall);
            }
            else if (type == PartType.Edge)
            {
                bp.parts.RemoveAll(p => p.type == PartType.Decoration || p.type == PartType.Edge || p.type == PartType.Wall);
                var edge = Library.New(type, choice); edge.width = 5; edge.colors = Pigment.Ramp(0xd39747); bp.parts.Add(edge);
            }
            else
            {
                bp.parts.Clear(); bp.parts.Add(Library.New(PartType.Surface, choice)); bp.parts.Add(Library.New(PartType.Texture));
            }
            result = Texture(new Loom(bp).Tile(type == PartType.Edge || type == PartType.Wall ? 0 : 46, 0), 32);
            tiles.Add(key, result); return result;
        }
        int Browse(Part p, string[] options)
        {
            int value=p.choice;
            const int perPage=24;
            // The large libraries are grouped in six variants per family. Show one
            // representative per family until the user searches for a specific treatment.
            if(browserLayer!=active) { page=value/(6*perPage);filter="";browserLayer=active; }
            Row();
            Title(p.type+" library");
            GUILayout.FlexibleSpace();
            string next=EditorGUILayout.TextField(filter,EditorStyles.toolbarSearchField,Width(127));
            if(Btn("Clear",Width(48))) next="";
            End();
            if(next!=filter) { filter=next; page=0; }
            int[] ids=filter.Length==0
                ? Enumerable.Range(0,options.Length/6).Select(i=>i*6+value%6).ToArray()
                : Enumerable.Range(0,options.Length).Where(i=>options[i].IndexOf(filter,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            page=Mathf.Clamp(page,0,Math.Max(0,(ids.Length-1)/perPage));
            int start=page*perPage;
            int columns=Math.Min(12,Math.Max(1,ids.Length-start));
            int rowCount=ids.Length==0?0:ids.Length-start<=12?1:2;
            float rowHeight=position.height<650?34:42;
            var area=GUILayoutUtility.GetRect(1,rowHeight*rowCount,GUILayout.ExpandWidth(true));
            float col=Math.Min(72,(area.width+3)/columns);
            for(int i=0;i<perPage && start+i<ids.Length;i++)
            {
                int id=ids[start+i];
                var r=new Rect(area.x+i%columns*col,area.y+i/columns*rowHeight,col-3,rowHeight-3);
                if(Thumbnail(r,Sample(p.type,id),options[id],value==id && !p.art.Valid)) value=id;
            }
            Row();
            if(ids.Length>perPage)
            {
                if(Btn("‹",Width(31))) page=Math.Max(0,page-1);
                GUILayout.Label((start+1)+" – "+Math.Min(start+perPage,ids.Length)+" of "+ids.Length,Width(93));
                if(Btn("›",Width(31)) && start+perPage<ids.Length) page++;
            }
            else GUILayout.Label(ids.Length==0?"No matches":"All variants",Width(101));
            int chosen=EditorGUILayout.Popup(value,options);
            if(chosen!=value) {page=chosen/(6*perPage);filter="";}
            End();
            return chosen;
        }
    }
}
