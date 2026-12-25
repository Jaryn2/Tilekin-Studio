#if UNITY_EDITOR
// Copy to Assets/Editor in a disposable test project containing Tilekin.
// Run Unity with -batchmode -quit -executeMethod WorkshopPreviews.Check.
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Tilekin;
using Tilekin.Editor;

public static class WorkshopPreviews
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    public static void Check()
    {
        string[] pages={
            "Second|Mix %|Block size|RGB steps|Detail %|Outline|Outline ink|Repair seams",
            "Thickness|Ends|Overhang|Roots|Vines|Under shade|Side width|Left face|Right face|Island taper|Rise %|Ladder|Rung gap|Rail|One-way|Crack depth %|Breakable|Hits to break|Shape ledges|Clean|Overgrown|Ruined|Rocky|Natural",
            "Layer|Width in tiles|Gap|Chance %|Draw stencil|Apply canvas|Invert mask|Expand|Shrink",
            "Replace|Find|Replace with|Tolerance|Grade|Hue|Saturation|Lightness|Contrast|Warmth|Add adjustment",
            "Use weights|Avoid repeats|Patch size|Pattern seed|Diagonal bands|Hide unused|Fill|Hue ±|Saturation ±|Light ±|Equal|Reverse|Rare details",
            "Shape and light|Grass cover|Snow caps|Erosion|Cliff depth|Sun strength|Sun angle|Blend with|Blend amount|End slopes|Material|Label|Neighbor|Third tile|Transition|Strength %|Depth|Use diagonals|Foam FPS|Foam frame|Quarter turns|Coastal starter",
            "Animate|Frames|Speed|Reverse|Start offset|Rest ticks|Extra rest ≤|Repeat %|Active %|Playback|Wind gusts|Flow wave|Ticks right|Ticks up|Layer|Loops|Travel X|Travel Y|Random starts|Speed variation ±%|Draw motion mask|Apply canvas|Invert motion mask",
            "Enable|Rain|Wetness|Snow|Snow % / s|Ice|Wind|Wind speed|New grass|Moss|Corruption|Spread|Footprints|Ripples|Bend grass|Glints|Glow ink|Blend seconds|Effect|Color|Coverage %",
            "Feature|Shape|Link canvas|Lock ink here|Lock on all|Rotate|Mirror X|Mirror Y|Cut painted pixels",
            "Default|Trace alpha|Shape|Override|Use friction|Friction|Material|Move factor|Step damage|Surface name|Step sound|Step effect|Place prefab|Frequency %|Min gap|Top only|Mirror props",
            "Rule Tile|Connections|Interior fills|Rule animation|Test neighbors|Custom rules|Separate maps|Lighting PNGs|Emission min|Settings JSON|Live preview|Width|Existing brush|Painted map",
            "Category|Notes|First layer|Last layer|Search|Favorites only|Saved|Compare tile|Mark changes|Change|Roll seed"
        };
        var window=ScriptableObject.CreateInstance<StudioWindow>();
        var type=typeof(StudioWindow);
        var doc=(StudioDesign)type.GetField("draft",Flags).GetValue(window);
        var original=doc.design;
        var render=type.GetMethod("Illustrate",Flags);
        var hint=type.GetMethod("ExampleTip",BindingFlags.NonPublic|BindingFlags.Static);
        int count=0;
        try
        {
            // Every illustrated setting must be reachable through search, including
            // settings with the same name on more than one Workshop page.
            var search=type.GetMethod("FindSettings",Flags);
            var matches=(System.Collections.Generic.List<(int page,string key,int score)>)type.GetField("matches",Flags).GetValue(window);
            void Find(string term)=>search.Invoke(window,new object[]{term});
            int indexed=0;
            for(int page=0;page<pages.Length;page++)
            foreach(string key in pages[page].Split('|'))
            {
                Find(key);
                if(!matches.Any(item=>item.page==page&&item.key==key))throw new Exception("Missing search result "+page+"/"+key);
                indexed++;
            }
            foreach(var test in new[]{("slope","Rise %"),("Water","Ripples"),("auto tile","Rule Tile"),
                ("random speed","Speed variation ±%"),("animation speed","Speed"),("brightness","Lightness")})
            {
                Find(test.Item1);
                if(!matches.Any(item=>item.key==test.Item2))throw new Exception("Missing alias "+test.Item1);
            }
            Find("  ");
            if(matches.Count>0)throw new Exception("Search did not clear");
            Debug.Log("Workshop search passed for "+indexed+" settings and 6 aliases.");
            foreach(int preset in new[]{0,2,3})
            {
                var d=doc.design=Library.Preset(preset);
                d.size=preset==2?64:preset==0?16:8;
                d.tools.platform.enabled=true;
                d.tools.adjustments.Add(new Adjustment{hue=100});
                if(preset==2)type.GetMethod("CoastalSet",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{d});
                string before=EditorJsonUtility.ToJson(doc);
                for(int j=0;j<pages.Length;j++)
                foreach(string key in pages[j].Split('|'))
                foreach(bool icon in new[]{false,true})
                {
                    var tip=(string)hint.Invoke(null,new object[]{j,key});
                    if(string.IsNullOrEmpty(tip)||j!=1&&tip.StartsWith("Try this platform"))throw new Exception("Missing tip for "+key);
                    var pair=render.Invoke(window,new object[]{j,key,0,icon});
                    object Read(string field)=>pair.GetType().GetField(field).GetValue(pair);
                    int[] left=(int[])Read("left"),right=(int[])Read("right");
                    if(left.Length==0||right.Length==0||Math.Sqrt(right.Length)%1!=0||Math.Sqrt(left.Length)%1!=0)
                        throw new Exception("Invalid comparison for "+key);
                    var move=(Func<double,int[]>)Read("motion");
                    if(move!=null&&move(2.18).Length!=right.Length)throw new Exception("Invalid animation for "+key);
                    if(icon&&move==null&&left.SequenceEqual(right))throw new Exception("No visual difference in "+key);
                    count++;
                }
                if(before!=EditorJsonUtility.ToJson(doc))throw new Exception("Preview modified the draft");
            }
            Debug.Log("Workshop previews passed across "+count+" cases.");
        }
        finally
        {
            doc.design=original;
            UnityEngine.Object.DestroyImmediate(window);
        }
    }
}
#endif
