using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        static readonly KeyCode[] DefaultKeys={KeyCode.B,KeyCode.E,KeyCode.G,KeyCode.R,KeyCode.I,KeyCode.S,KeyCode.M,KeyCode.T,KeyCode.F,KeyCode.Space,KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Alpha4,KeyCode.Alpha5,KeyCode.Alpha6,KeyCode.Alpha7,KeyCode.Alpha8,KeyCode.Alpha9,KeyCode.K,KeyCode.F1,KeyCode.F2,KeyCode.F3,KeyCode.F4,KeyCode.F5,KeyCode.F6,KeyCode.F7,KeyCode.F8,KeyCode.F9,KeyCode.F10};
        KeyCode[] bindings;
        int listen=-1;
        int accent;
        bool bright;
        readonly HashSet<string> stars=new HashSet<string>();
        readonly Dictionary<string,object> originals=new Dictionary<string,object>();
        string resetId;
        void LoadComfort()
        {
            lastSettings.Clear();lastSettings.AddRange(EditorPrefs.GetString(Pref("lastSettings"),"").Split('|').Where(t=>t.Contains("/")));
            LoadOptions();uiScale=Mathf.Clamp(EditorPrefs.GetFloat(Pref("zoom"),1),.8f,1.5f);
            editorSplit=EditorPrefs.GetFloat(Pref("split"),.45f);
            divider=EditorPrefs.GetFloat(Pref("deskSplit"),.54f);
            bright=EditorPrefs.GetBool(Pref("light"));
            accent=EditorPrefs.GetInt(Pref("accent"),0x77edc7);
            easy=EditorPrefs.GetBool(Pref("easy"));
            compactSheet=EditorPrefs.GetBool(Pref("compact"),compactSheet);
            bindings=DefaultKeys.Select((k,i)=>(KeyCode)EditorPrefs.GetInt(Pref("key"+i),(int)k)).ToArray();
            void Read(string key,List<int> colors)
            {
                colors.Clear();
                foreach(string s in EditorPrefs.GetString(Pref(key),"").Split(','))if(int.TryParse(s,out int n))colors.Add(n);
            }
            Read("inks",recentInks);Read("favorites",savedInks);
            stars.Clear();foreach(string key in EditorPrefs.GetString(Pref("stars"),"").Split('|'))if(key!="")stars.Add(key);
            Theme();
        }
        void Theme()
        {
            Back=ColorOf(bright?0xe2ebf1:0x121820);Panel=ColorOf(bright?0xf7fafc:0x202932);
            Card=ColorOf(bright?0xfafcff:0x303e4b);Rule=ColorOf(bright?0x607a8f:0x566b7d);
            Chalk=ColorOf(bright?0x162630:0xf5f6ed);Faint=ColorOf(bright?0x354f62:0xbacbd8);
            Honey=ColorOf(bright?0x844510:0xffd28a);
            Color tint=ColorOf(accent);
            Aqua=bright?Color.Lerp(tint,Color.black,.71f):Color.Lerp(tint,Color.white,.24f);
            Selected=Color.Lerp(Panel,tint,bright?.18f:.16f);
            Jade=bright?Color.Lerp(Color.white,tint,.4f):Color.Lerp(Back,tint,.34f);
            Clay=ColorOf(bright?0xffdfbf:0x66482e);AccessColors();
        }
        Color InspectorSurface=>EditorGUIUtility.isProSkin?ColorOf(0x202932):ColorOf(0xd6dadd);
        void Shortcuts()
        {
            var e=Event.current;
            if(e.type!=EventType.KeyDown||EditorGUIUtility.editingTextField)return;
            if(listen>=0)
            {
                if(e.keyCode==KeyCode.Escape)listen=-1;
                else if(e.keyCode!=KeyCode.None&&!e.control&&!e.command&&!e.alt)
                {
                    int other=Array.IndexOf(bindings,e.keyCode);
                    if(other>=0)bindings[other]=bindings[listen];
                    bindings[listen]=e.keyCode;listen=-1;
                    for(int i=0;i<bindings.Length;i++)EditorPrefs.SetInt(Pref("key"+i),(int)bindings[i]);
                }
                e.Use();Repaint();return;
            }
            if(desk==Playtest&&HandlePlay(e))return;
            if((e.command||e.control)&&e.keyCode==KeyCode.K&&!classicMode){e.Use();if(home||!advanced)ResumeAdvanced();NavigateDesk(Finder);}
            if(home||classicMode||!advanced||e.command||e.control||e.alt||e.shift)return;
            if(desk<0&&e.keyCode==KeyCode.Escape&&focusCanvas){focusCanvas=false;e.Use();Repaint();return;}
            int k=Array.IndexOf(bindings,e.keyCode);
            if(k<0)return;
            if(k>=20)
            {
                if(tab==3&&desk<0){tool=Tool.Pencil;stroke=(Stroke)(k-20);selected=false;e.Use();Repaint();}
                return;
            }
            if(k>=10){e.Use();NavigateDesk(k-10);}
            if(k<8&&tab==3&&desk<0)tool=(Tool)k;
            else if(k==8){focusCanvas=!focusCanvas;advancedControls=deskControls=false;}
            else if(k==9&&(bindings[k]!=KeyCode.Space||GUIUtility.keyboardControl==0||desk==AnimationDesk))paused=!paused;
            else return;
            e.Use();Repaint();
        }
        void AppearanceStage(Rect area)
        {
            StageCaption(area,"Studio preferences","Appearance and shortcuts are saved on this computer.");
            var tile=new Rect(area.center.x-60,area.y+60,120,120);
            GUI.DrawTexture(tile,Glyph(Sprout));
            if(area.height<250)return;
            float col=(area.width+4)/3;
            for(int i=0;i<3;i++)
            {
                var r=new Rect(area.x+i*col,area.y+204,col-4,34);
                ControlFace(r,i==1,false,false,i==2?Jade:(Color?)null);
                Label(r,new[]{"Default","Selected","Action"}[i],12,i==1?Aqua:Chalk,true,TextAnchor.MiddleCenter);
            }
            if(area.height<=290)return;
            Label(new Rect(area.x,area.y+253,area.width,22),"Right-click a Workshop setting to favorite it.",12,Faint,true);
            var favoritesArea=new Rect(area.x,area.y+282,area.width,area.height-282);
            deskScroll=GUI.BeginScrollView(favoritesArea,deskScroll,new Rect(0,0,area.width-16,stars.Count*34));
            int j=0;
            foreach(var key in stars.OrderBy(x=>x))
            {
                string[] parts=key.Split(new[]{'/'},2);
                if(!int.TryParse(parts[0],out int p)||p>=12||p<0)continue;
                if(NavButton(new Rect(0,34*j++,area.width-16,30),Pages[p]+"   /   "+parts[1],p))
                    OpenStar(p,parts[1]);
            }
            GUI.EndScrollView();
        }
        void OpenStar(int p,string name)
        {
            BackToDesign();Jump(p);advancedControls=true;targetSetting=name;revealAt=-1;reveal=true;
            Repaint();
        }
        void StarMenu()
        {
            var menu=new GenericMenu();
            menu.AddItem(new GUIContent("Workshop favorites and recent settings"),false,()=>ShowDesk(WorkshopDesk));
            menu.AddItem(new GUIContent("Tutorial for this page"),false,LessonForPage);
            menu.AddItem(new GUIContent("Enlarge this example"),false,()=>ShowDesk(WorkshopDesk));
            if(stars.Count==0)menu.AddDisabledItem(new GUIContent("Right-click a Workshop setting to add it"));
            foreach(var s in stars)
            {
                var pair=s.Split('/');
                if(pair.Length<2||!int.TryParse(pair[0],out int p)||(uint)p>=12)continue;
                string name=s.Substring(pair[0].Length+1);
                menu.AddItem(new GUIContent(Pages[p]+"   ·   "+name),false,()=>OpenStar(p,name));
            }
            menu.ShowAsContext();
        }
        void OptionsPanel()
        {
            ExtraOptions();Title("Appearance");
            bool lightMode=Toggle("Light workspace",bright);
            int tint=InkField("Accent",accent);
            if(lightMode!=bright||tint!=accent)
            {
                accent=tint;bright=lightMode;EditorPrefs.SetInt(Pref("accent"),accent);EditorPrefs.SetBool(Pref("light"),bright);Theme();
            }
            Note("Native inspector fields follow the Unity theme.");
            float scale=EditorGUILayout.Slider("Interface scale",uiScale,.8f,1.5f);
            if(DisplayScale<uiScale-.001f)Note("Zoom fits this tab at "+Mathf.RoundToInt(DisplayScale*100)+"%. Widen or undock it to use your chosen scale.");
            if(scale!=uiScale){uiScale=scale;EditorPrefs.SetFloat(Pref("zoom"),scale);Repaint();}
            bool simple=Toggle("Beginner mode",easy);
            if(simple!=easy){easy=simple;EditorPrefs.SetBool(Pref("easy"),easy);}
            Note("Beginner mode opens Guided when you enter Advanced. Choose Advanced there for all controls.");
            if(Btn("Browse tutorials"))BeginLesson();
            if(Btn("Clear preview cache"))ReleasePreviews();
            if(Btn("Help and updates"))NavigateDesk(HelpDesk);
            Title("Keyboard shortcuts");
            shortcutQuery=EditorGUILayout.TextField("Filter shortcuts",shortcutQuery);
            Note("Choose a key, then press its replacement. Escape cancels. Reused keys swap places.");
            for(int i=0;i<bindings.Length;i++)
            {
                string action=i<8?ToolLabels[i]:i==8?"Maximize canvas":i==9?"Play or pause":i>=20?"Stroke   /   "+(Stroke)(i-20):extraBindings[i-10];
                if((action+" "+bindings[i]).IndexOf(shortcutQuery,StringComparison.OrdinalIgnoreCase)<0)continue;
                Row();GUILayout.Label(action);
                if(Btn(listen==i?"Press a key":bindings[i].ToString(),Width(112))){listen=i;GUI.FocusControl(null);}
                End();
            }
            if(Btn("Restore interface defaults"))
            {
                foreach(string key in new[]{"light","accent","easy","zoom","split","deskSplit","contrast","reduce","performance","expert"})EditorPrefs.DeleteKey(Pref(key));
                for(int i=0;i<bindings.Length;i++)EditorPrefs.DeleteKey(Pref("key"+i));
                listen=-1;hideExamples=false;LoadComfort();Repaint();
            }
        }
        T FieldMenu<T>(string name,T previous,ref Rect rect)
        {
            if(desk>=0||!advanced||home)return previous;
            CheckLastField(name,rect);
            string key=watching?workPage+"/"+name:"editor/"+tab+"/"+active+"/"+name;
            if(!originals.ContainsKey(key))originals[key]=previous;
            var input=Event.current;
            if(GUI.enabled&&input.type==EventType.MouseDown&&input.button==0&&input.clickCount==2&&
                rect.Contains(input.mousePosition)&&input.mousePosition.x<rect.x+EditorGUIUtility.labelWidth)
            {
                Undo.RecordObject(draft,"Reset "+name);resetId=key;input.Use();
            }
            if(originals[key] is T original&&!EqualityComparer<T>.Default.Equals(original,previous)&&rect.width>215)
            {
                EditorGUI.DrawRect(new Rect(rect.x-3,rect.y+3,2,rect.height-6),Honey);
                var reset=new Rect(rect.xMax-24,rect.y,24,21);
                rect.xMax-=28;
                if(KeyButton(reset,"↶",false,"Restore "+name+" to "+original,null,14))resetId=key;
            }
            if(resetId==key&&GUI.enabled&&originals[key] is T value)
            {
                resetId=null;GUI.changed=true;QueueSave();Invalidate();return value;
            }
            var e=Event.current;
            if(GUI.enabled&&rect.Contains(e.mousePosition))
            {
                if(e.type==EventType.ContextClick)
                {
                    var menu=new GenericMenu();
                    int page=workPage;bool isWorkshop=watching;
                    menu.AddItem(new GUIContent("Explain "+name),false,()=>{
                        definition=name+"\n"+(isWorkshop?ExampleTip(page,name):"Try a small change and use the reset arrow to compare.");
                        ShowDesk(Finder);findQuery=name;deskControls=true;
                    });
                    menu.AddItem(new GUIContent("Reset "+name+" to "+originals[key]),false,()=>{
                        Undo.RegisterCompleteObjectUndo(draft,"Reset "+name);resetId=key;Repaint();
                    });
                    menu.AddItem(new GUIContent("Pin design for comparison"),false,()=>{PinDesign(D,"Before "+name);ShowNotification(new GUIContent("Pinned. Edit the value and open Compare."));});
                    if(lastFieldName==name&&lastFieldDesign!=null)
                        menu.AddItem(new GUIContent("Highlight changes"),false,()=>{PinDesign(lastFieldDesign,"Before "+name);compareMode=2;ShowDesk(CompareDesk);});
                    if(watching)
                    {
                        menu.AddItem(new GUIContent("Compare examples"),false,()=>{ShowDesk(WorkshopDesk);PickExample(page+"/"+name);});
                        menu.AddItem(new GUIContent("Tutorial for this page"),false,LessonForPage);
                        bool on=stars.Contains(key);
                        menu.AddItem(new GUIContent(on?"Remove favorite":"Add to favorites"),false,()=>{
                            if(!stars.Remove(key))stars.Add(key);
                            EditorPrefs.SetString(Pref("stars"),string.Join("|",stars));Repaint();
                        });
                    }
                    menu.ShowAsContext();e.Use();
                }
            }
            return previous;
        }
    }
}
