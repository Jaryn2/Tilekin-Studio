using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        static readonly string[] Families={"Terrain","Artwork","World","Project"};
        static readonly int[][] ToolsByFamily={
            new[]{0,1,5},new[]{8,3,2},new[]{4,6,7},new[]{9,11,10}
        };
        static readonly int[] ToolOrder=ToolsByFamily.SelectMany(row=>row).ToArray();
        static readonly string[] LayoutChoices={"Automatic","Sidebar","Categories","Compact"};
        const string SearchName="Tilekin.Workshop.Find";
        const string LayoutPref="Tilekin.Workshop.Navigation";
        int navMode=-1,hiddenGroups,selection;
        Vector2 navScroll,matchScroll;
        string filterText="",targetSetting,lastFilter;
        bool focusSearch,reveal;
        double highlightUntil;
        [SerializeField] int priorTab;
        bool sidebarVisible,scrollToPage;
        float revealAt;
        readonly HashSet<string> folds=new HashSet<string>();
        readonly List<(int page,string key,int score)> matches=new List<(int,string,int)>();
        static readonly string[] IndexText={
            "Second|Mix %|Block size|RGB steps|Detail %|Outline|Outline ink|Repair seams|Check all fill seams",
            "Thickness|Ends|Overhang|Roots|Vines|Under shade|Side width|Left face|Right face|Island taper|Rise %|Ladder|Rung gap|Rail|One-way|Crack depth %|Breakable|Hits to break|Shape ledges|Clean|Overgrown|Ruined|Rocky|Natural|Generate islands|Switch to platformer",
            "Layer|Width in tiles|Gap|Chance %|Draw stencil|Apply canvas|Invert mask|Expand|Shrink|Load mask|Draw a new stamp",
            "Replace|Find|Replace with|Tolerance|Grade|Hue|Saturation|Lightness|Contrast|Warmth|Add adjustment",
            "Use weights|Avoid repeats|Patch size|Pattern seed|Diagonal bands|Hide unused|Fill|Hue ±|Saturation ±|Light ±|Equal|Reverse|Rare details|Shuffle slots|Normalize|Paint a full test patch",
            "Shape and light|Grass cover|Snow caps|Erosion|Cliff depth|Sun strength|Sun angle|Blend with|Blend amount|End slopes|Material|Label|Neighbor|Third tile|Transition|Strength %|Depth|Use diagonals|Foam FPS|Foam frame|Quarter turns|Coastal starter|Build transition palette|Add current fill|Add PNG",
            "Timeline and GIF export|Animate|Frames|Speed|Reverse|Start offset|Rest ticks|Extra rest ≤|Repeat %|Active %|Playback|Wind gusts|Flow wave|Ticks right|Ticks up|Layer|Loops|Travel X|Travel Y|Random starts|Speed variation ±%|Draw motion mask|Apply canvas|Invert motion mask|Import animated PNG strip or grid",
            "Enable|Rain|Wetness|Snow|Snow % / s|Ice|Wind|Wind speed|New grass|Moss|Corruption|Spread|Footprints|Ripples|Bend grass|Glints|Glow ink|Blend seconds|Effect|Color|Coverage %",
            "Inspect all tiles|Feature|Shape|Link canvas|Lock ink here|Lock on all|Rotate|Mirror X|Mirror Y|Cut painted pixels|Draw center|Edit canvas|Import Compact or Hollow PNG|Unpack arbitrary grid to library",
            "Inspect collisions on map|Default|Trace alpha|Shape|Override|Use friction|Friction|Material|Move factor|Step damage|Surface name|Step sound|Step effect|Place prefab|Frequency %|Min gap|Top only|Mirror props",
            "Test rules|Export preview|Rule Tile|Connections|Interior fills|Rule animation|Test neighbors|Custom rules|Separate maps|Lighting PNGs|Emission min|Settings JSON|Live preview|Width|Existing brush|Painted map|Build Unity set|Tile Palette|Check match|Update existing artwork…",
            "Category|Notes|First layer|Last layer|Search|Favorites only|Saved|Compare tile|Mark changes|Change|Roll seed|Save snapshot|Save group|Compare three variations"
        };

        static string AlsoKnownAs(int page,string key)
        {
            switch(key)
            {
                case "Rise %":return "slope ramp incline platformer";
                case "Feature":return "corner corners edges side top bottom draw link";
                case "Shape":return page==8?"protect pixels":"collider collision";
                case "Thickness":return "platformer ledges cliff height";
                case "Block size":return "pixels pixelate chunky";
                case "Lightness":return "brightness darkness";
                case "Warmth":return "temperature";
                case "Coverage %":case "Effect":return "atmosphere particles petals leaves bubbles fireflies sparks ash";
                case "Speed variation ±%":return "randomize animation speed random speed";
                case "Random starts":return "stagger animation frame offset sync";
                case "Foam FPS":case "Ripples":return "water waves";
                case "Default":case "Trace alpha":return "collision collider polygon hitbox";
                case "Step sound":return "audio footsteps";
                case "Rule Tile":return "rules rule tiles ruletile autotile auto tile paint";
                case "Coastal starter":return "sand grass water shoreline";
                case "Place prefab":return "props";
                case "Use weights":return "random distribution odds";
                case "Save snapshot":return "save backup version history";
                case "Lighting PNGs":return "normal maps height occlusion emission";
                case "Import Compact or Hollow PNG":return "sprite sheet spritesheet atlas";
                case "Existing brush":return "refresh update existing artwork";
                case "Separate maps":return "tilemap layers";
                default:return "";
            }
        }
        static readonly string[] PageTerms={
            "texture surface blend","platform platformer ledge cliff","masks stencil stamps","palette adjustment recolor",
            "weights distribution","terrain blending junction materials","animation motion timing","weather climate seasons",
            "drawing artwork corners edges","collision gameplay","build palette assets unity","saved snapshots history"
        };
        // Only the short label list is searched. Never instantiate or modify a
        // design just to discover controls hidden behind a conditional option.
        void FindSettings(string words)
        {
            if(lastFilter==words)return;
            lastFilter=words;selection=0;matchScroll=Vector2.zero;matches.Clear();
            var q=words.Trim().ToLowerInvariant();
            if(q.Length==0)return;
            var tokens=q.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            foreach(int page in ToolOrder)
            {
                string name=Pages[page].ToLowerInvariant();
                void Test(string key)
                {
                    string term=key.ToLowerInvariant();
                    string extra=key==""?PageTerms[page]:AlsoKnownAs(page,key);
                    string line=name+" "+term+" "+extra+" "+PageTerms[page];
                    if(!tokens.All(t=>line.Contains(t)))return;
                    if(key!=""&&!tokens.Any(t=>term.Contains(t)||extra.Contains(t)||name.Contains(t)))return;
                    int score=(term==q||key==""&&name==q)?0:term.StartsWith(q)?1:key==""?2:term.Contains(q)?3:4;
                    matches.Add((page,key,score));
                }
                Test("");
                foreach(var label in IndexText[page].Split('|'))Test(label);
            }
            matches.Sort((a,b)=>a.score!=b.score?a.score.CompareTo(b.score):a.page!=b.page?
                a.page.CompareTo(b.page):String.CompareOrdinal(a.key,b.key));
        }
        void ClearSearch()
        {
            filterText="";FindSettings("");focusSearch=false;GUI.FocusControl(null);
            EditorGUIUtility.editingTextField=false;Repaint();
        }
        void OpenMatch(int index)
        {
            if(index<0||index>=matches.Count)return;
            var hit=matches[index];
            ClearSearch();
            if(hit.key=="Timeline and GIF export"){NavigateDesk(AnimationDesk);return;}
            if(hit.key=="Inspect all tiles"){NavigateDesk(Gallery);return;}
            if(hit.key=="Test rules"){NavigateDesk(RuleDesk);return;}
            if(hit.key=="Export preview"){NavigateDesk(Publish);return;}
            if(hit.key=="Inspect collisions on map"){NavigateDesk(Sandbox);return;}
            Jump(hit.page);
            if(hit.key!="")
            {
                targetSetting=hit.key;reveal=true;revealAt=-1;
                if(hit.page==10&&Array.IndexOf(RuleHelp,hit.key)>=0)
                {
                    studioRules.open=true;
                    SelectExample(hit.key,studioRules.test);
                }
            }
            // The destination may have a different IMGUI tree. Re-layout
            // before drawing its controls, including on keyboard activation.
            GUIUtility.ExitGUI();
        }
        static readonly string[] RuleHelp={"Rule Tile","Connections","Interior fills","Rule animation","Test neighbors","Custom rules"};
        bool Section(string title,bool initial=true)
        {
            var id=(workshop?workPage:-(tab+1))+"/"+title;
            if(reveal||WorkshopTour&&lessonReveal&&workPage==CurrentLesson.page)
            {
                if(initial)folds.Remove(id);else folds.Add(id);
            }
            bool open=initial!=folds.Contains(id);
            GUILayout.Space(5);
            Rect r=GUILayoutUtility.GetRect(1,29,GUILayout.ExpandWidth(true));
            bool hover=r.Contains(Event.current.mousePosition);
            if(Activate(r))
            {
                if(!folds.Remove(id))folds.Add(id);
                Repaint();GUIUtility.ExitGUI();
            }
            EditorGUIUtility.AddCursorRect(r,MouseCursor.Link);
            EditorGUI.DrawRect(r,hover?Card:Back);
            Label(new Rect(r.x+9,r.y,r.width-40,r.height),title,13,open?Chalk:Faint,true);
            Label(new Rect(r.xMax-30,r.y,30,r.height),open?"−":"+",15,Aqua,true,TextAnchor.MiddleCenter);
            GUILayout.Space(3);
            return open;
        }
        void TrackSetting(string key,Rect rect)
        {
            if(!watching||key!=targetSetting||Event.current.type!=EventType.Repaint)return;
            if(reveal&&revealAt<0)revealAt=rect.y;
            if(reveal||highlightUntil>EditorApplication.timeSinceStartup)
            {
                EditorGUI.DrawRect(new Rect(0,rect.y,3,Mathf.Min(28,rect.height)),Honey);
                EditorGUI.DrawRect(new Rect(4,rect.y,rect.xMax-4,Mathf.Min(28,rect.height)),new Color(1,.75f,.34f,.13f));
            }
        }
        void EndReveal()
        {
            if(!workshop||!reveal||Event.current.type!=EventType.Repaint)return;
            reveal=false;
            if(revealAt>=0)
            {
                rightScroll.y=Mathf.Max(0,revealAt-46);
                highlightUntil=EditorApplication.timeSinceStartup+2;
                Repaint();
            }
            else
            {
                string message=workPage==1?(D.view!=View.Platformer?"Switch to platformer to edit ledges":
                        targetSetting=="Hits to break"?"Enable Breakable first":"Enable Ladder first"):
                    workPage==2?"Choose an artwork layer and draw or load a mask":
                    workPage==3?"Add or enable a color adjustment":
                    workPage==5?"Choose two different materials first":
                    workPage==11?"Select a saved snapshot first":
                    workPage==8?"Link a drawing to edit it":
                    workPage==9?"Enable friction or assign a prefab first":
                    workPage==10?"Open the related export option first":
                    workPage==6?"Enable flow or apply a motion mask first":"Enable the related option on this page";
                ShowNotification(new GUIContent(message));targetSetting=null;
            }
        }
        void SearchBox(Rect r)
        {
            var e=Event.current;
            bool focused=GUI.GetNameOfFocusedControl()==SearchName;
            if(focused&&e.type==EventType.KeyDown)
            {
                if(e.keyCode==KeyCode.Escape){ClearSearch();e.Use();GUIUtility.ExitGUI();}
                else if(matches.Count>0)
                {
                    if(e.keyCode==KeyCode.Return||e.keyCode==KeyCode.KeypadEnter){e.Use();OpenMatch(selection);}
                    else if(e.keyCode==KeyCode.UpArrow||e.keyCode==KeyCode.DownArrow)
                    {
                        selection=Mathf.Clamp(selection+(e.keyCode==KeyCode.UpArrow?-1:1),0,matches.Count-1);
                        matchScroll.y=Mathf.Max(0,(selection-1)*40);
                        e.Use();Repaint();
                    }
                }
            }
            PaintBox(r,TilesetExport.ColorOf(0x121820),focused?Aqua:Rule);
            GUI.DrawTexture(new Rect(r.x+8,r.center.y-8,16,16),Glyph(Lens));
            var field=new Rect(r.x+28,r.y+3,r.width-54,r.height-6);
            var style=new GUIStyle(EditorStyles.textField){fontSize=12,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(2,2,0,0)};
            foreach(var state in new[]{style.normal,style.focused,style.hover,style.active})
            {state.textColor=TilesetExport.ColorOf(0xf5f6ed);state.background=null;state.scaledBackgrounds=Array.Empty<Texture2D>();}
            bool changed=GUI.changed,hadResults=filterText.Trim().Length>0;
            GUI.SetNextControlName(SearchName);
            filterText=EditorGUI.TextField(field,filterText,style);
            // The field may just have been made visible from the Preview pane.
            // Unity registers named controls during repaint.
            if(focusSearch&&Event.current.type==EventType.Repaint)
            {
                EditorGUI.FocusTextInControl(SearchName);
                focusSearch=false;Repaint();
            }
            if(filterText.Length==0&&!focused)Label(new Rect(field.x+2,field.y,r.width-34,field.height),
                r.width>182?"Search Workshop":"Search",12,TilesetExport.ColorOf(0xb1c1cd));
            if(filterText.Length>0&&KeyButton(new Rect(r.xMax-27,r.center.y-12,24,24),"×",false,"Clear search"))ClearSearch();
            GUI.changed=changed;
            FindSettings(filterText);
            if(hadResults&&filterText.Trim().Length==0){Repaint();GUIUtility.ExitGUI();}
        }
        void SearchResults(Rect r)
        {
            if(matches.Count==0)
            {
                Label(new Rect(r.x+6,r.y+10,r.width-12,24),"No matching settings",14,Chalk,true);
                Label(new Rect(r.x+6,r.y+38,r.width-12,22),"Try slope, water, animation or rules.",12,Faint);
                if(KeyButton(new Rect(r.x+6,r.y+72,136,30),"Clear search"))ClearSearch();
                return;
            }
            Label(new Rect(r.x+4,r.y,r.width-8,24),matches.Count+(matches.Count==1?" result":" results")+"     ·     ↑ ↓  Select     Enter  Open     Esc  Clear",11,Faint);
            r.yMin+=28;
            float w=r.width-17;
            matchScroll=GUI.BeginScrollView(r,matchScroll,new Rect(0,0,w,matches.Count*40));
            int open=-1;
            for(int i=0;i<matches.Count;i++)
            {
                var item=matches[i];
                var rect=new Rect(0,i*40,w,37);
                string title=item.key==""?Pages[item.page]:item.key;
                float room=w-132;
                var style=Font(12,Chalk,true);
                if(style.CalcSize(new GUIContent(title)).x>room)
                {
                    while(title.Length>1&&style.CalcSize(new GUIContent(title+"…")).x>room)title=title.Substring(0,title.Length-1);
                    title+="…";
                }
                if(NavButton(rect,title,item.page,i==selection,title==item.key?"":item.key,true))open=i;
                Label(new Rect(w-91,rect.y,82,37),item.key==""?"Page":Pages[item.page],11,Faint,false,TextAnchor.MiddleRight);
            }
            GUI.EndScrollView();
            if(open>=0)OpenMatch(open);
        }
        static int Family(int page)=>Array.FindIndex(ToolsByFamily,row=>Array.IndexOf(row,page)>=0);
        void SwitchTool(int page)
        {
            if(workPage==page&&workshop)return;
            Jump(page);GUIUtility.ExitGUI();
        }
        void NavMenu(Rect anchor,bool layout)
        {
            var menu=new GenericMenu();
            if(layout)
            {
                for(int i=0;i<LayoutChoices.Length;i++)
                {
                    int choice=i;
                    menu.AddItem(new GUIContent(LayoutChoices[i]),i==navMode,()=>{
                        navMode=choice;EditorPrefs.SetInt(LayoutPref,choice);Repaint();
                    });
                }
            }
            else foreach(int page in ToolOrder)
                menu.AddItem(new GUIContent(Families[Family(page)]+"/"+Pages[page]),page==workPage,()=>Jump(page));
            menu.DropDown(anchor);
        }
        void Sidebar(Rect area)
        {
            int rows=0;
            for(int i=0;i<4;i++)if((hiddenGroups&1<<i)==0)rows+=3;
            float h=rows*33+4*34+6;
            float width=area.width-(h>area.height?16:0);
            EditorGUI.DrawRect(area,Back);
            if(scrollToPage)
            {
                int family=Family(workPage);
                float start=4+(family+1)*34+Array.IndexOf(ToolsByFamily[family],workPage)*33;
                for(int i=0;i<family;i++)if((hiddenGroups&1<<i)==0)start+=99;
                navScroll.y=Mathf.Clamp(navScroll.y,Mathf.Max(0,start+34-area.height),start);
                scrollToPage=false;
            }
            navScroll=GUI.BeginScrollView(area,navScroll,new Rect(0,0,width,h));
            int next=-1;
            float y=4;
            for(int i=0;i<4;i++)
            {
                bool hidden=(hiddenGroups&1<<i)!=0;
                Rect label=new Rect(3,y,width-6,30);
                if(Activate(label)){hiddenGroups^=1<<i;Repaint();GUIUtility.ExitGUI();}
                EditorGUIUtility.AddCursorRect(label,MouseCursor.Link);
                Label(new Rect(12,y,width-42,30),Families[i].ToUpperInvariant(),11,Family(workPage)==i?Aqua:Faint,true);
                Label(new Rect(width-28,y,22,30),hidden?"+":"−",13,Faint,true,TextAnchor.MiddleCenter);
                y+=34;
                if(hidden)continue;
                foreach(int page in ToolsByFamily[i])
                {
                    if(NavButton(new Rect(4,y,width-8,31),Pages[page],page,workPage==page,"",true))next=page;
                    y+=33;
                }
            }
            GUI.EndScrollView();
            if(next>=0)SwitchTool(next);
        }

        // Keep the tool palette beside the inspector when it fits. The same
        // page IDs and scroll state survive every window width and layout.
        void Navigate(ref float x,ref float y,ref float width,float bottom)
        {
            if(navMode<0)navMode=Mathf.Clamp(EditorPrefs.GetInt(LayoutPref,0),0,3);
            float h=bottom-y;
            bool side=width>=553&&h>=370&&(navMode==0||navMode==1);
            sidebarVisible=side;
            if(side)
            {
                Sidebar(new Rect(x,y,153,h));
                x+=165;width-=165;
            }
            else if(width>=360&&h>=390&&navMode!=3)
            {
                float cw=(width+4)/4;
                int family=Family(workPage);
                for(int i=0;i<4;i++)
                    if(KeyButton(new Rect(x+i*cw,y,cw-4,26),Families[i],family==i,"",null,11)&&i!=family)
                        SwitchTool(ToolsByFamily[i][0]);
                y+=31;
                cw=(width+4)/3;
                for(int i=0;i<3;i++)
                {
                    int page=ToolsByFamily[family][i];
                    if(NavButton(new Rect(x+i*cw,y,cw-4,31),Pages[page],page,page==workPage))SwitchTool(page);
                }
                y+=38;
            }
            else
            {
                var tools=new Rect(x,y,width-76,30);
                if(NavButton(tools,Pages[workPage]+"   ▾",workPage,true,"Choose a Workshop page"))NavMenu(tools,false);
                int place=Array.IndexOf(ToolOrder,workPage);
                if(KeyButton(new Rect(x+width-70,y,32,30),"‹",false,"Previous tool",null,16))SwitchTool(ToolOrder[(place+ToolOrder.Length-1)%ToolOrder.Length]);
                if(KeyButton(new Rect(x+width-34,y,34,30),"›",false,"Next tool",null,16))SwitchTool(ToolOrder[(place+1)%ToolOrder.Length]);
                y+=37;
            }
        }
        bool InspectorTop(float x,ref float top,float w,float bottom)
        {
            float left=Mathf.Min(210,w*.47f),unit=left*.44f;
            if(KeyButton(new Rect(x,top,unit-3,31),"Editor",!workshop,"Layers, colors and setup"))
            {ClearSearch();if(workshop)BackTo(priorTab);GUIUtility.ExitGUI();}
            var workshopButton=new Rect(x+unit,top,left-unit,31);
            Spotlight(OpenWorkshop,workshopButton);
            if(KeyButton(workshopButton,"Workshop",workshop,"Open the Workshop"))
            {
                ClearSearch();
                if(!workshop)Jump(workPage);
                LessonAction(OpenWorkshop);
                GUIUtility.ExitGUI();
            }
            float layout=workshop?70:0;
            SearchBox(new Rect(x+left+8,top,w-left-layout-8,31));
            if(workshop)
            {
                if(KeyButton(new Rect(x+w-66,top,30,31),"★",false,"Favorites, recent settings and tutorials"))StarMenu();
                var button=new Rect(x+w-32,top,32,31);
                if(NavButton(button,"",LayoutGlyph,false,"Workshop layout"))NavMenu(button,true);
            }
            top+=40;
            if(filterText.Trim().Length==0)return false;
            SearchResults(new Rect(x,top,w,bottom-top));return true;
        }
    }
}
