using System;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        const int CompareDesk=10,WorkshopDesk=11,HelpDesk=12;
        Blueprint baseline,lastFieldDesign;
        string lastFieldName;
        void CheckLastField(string name,Rect field)
        {
            if(!field.Contains(Event.current.mousePosition))return;
            if(!GUI.enabled)
            {
                hoverMessage=tab==5&&!workshop?"Enable Apply style to edit these settings.":
                    P.locked?"Unlock the layer to edit this setting.":"Enable the parent option to edit this setting.";
            }
            else if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&
                (field.width>0&&(!watching||InsideInspector(Event.current.mousePosition))))
            {
                lastFieldName=name;
                lastFieldDesign=CopyOf(D);
            }
        }
        string baselineLabel;
        int compareMode,compareScene,compareRevision=-1,deltaCount,repeatCount,actorX=8,actorY=4;
        float compareZoom=1,dividerPosition=.5f,actorSize=1.5f;
        Vector2 comparePan;
        bool compareCollision,compareRepeat,compareActor,cycleLight;
        int actorInk=0xffcd62;
        Texture2D firstImage,lastImage,differenceImage;
        LightPhase compareLight=LightPhase.Day,renderedLight;
        Season compareSeason=Season.Summer;
        Patch comparePatch;
        readonly bool[] repeatCells=new bool[108];
        void FreeCompare()
        {
            DisposeTexture(ref firstImage);DisposeTexture(ref lastImage);DisposeTexture(ref differenceImage);
            compareRevision=-1;
        }
        void PinDesign(Blueprint design,string label)
        {
            baseline=CopyOf(design);baseline.Accept();baselineLabel=label;FreeCompare();
        }
        void CompareRecord(string id)
        {
            if(id.StartsWith("Assets/"))
            {
                var asset=AssetDatabase.LoadAssetAtPath<StudioDesign>(id);
                if(!asset)throw new InvalidOperationException("Continue this Classic set in Advanced to compare it.");
                PinDesign(asset.design,RecordLabel(id));
            }
            else
            {
                var temp=CreateInstance<StudioDesign>();
                try{EditorJsonUtility.FromJsonOverwrite(ReadRecord(id).studio,temp);PinDesign(temp.design,RecordLabel(id));}
                finally{DestroyImmediate(temp);}
            }
            compareMode=1;ShowDesk(CompareDesk);
        }
        int FillAt(int i)
        {
            int k=comparePatch.Index(i%12,i/12,D.seed);
            if(k>=46&&k<56)return W.variants.weighted?W.variants.Fill(i%12,8-i/12,D.seed):D.randomFill?k:46;
            return k;
        }
        void RenderComparison()
        {
            if(baseline==null)PinDesign(D,"First preview");
            var phase=cycleLight&&!reduceMotion?(LightPhase)((int)(EditorApplication.timeSinceStartup/2)%4):compareLight;
            if(firstImage&&compareRevision==revision&&renderedLight==phase)return;
            FreeCompare();renderedLight=phase;
            comparePatch=new Patch();
            if(compareScene==0)Array.Copy(draft.map.paint,comparePatch.paint,108);
            else if(compareScene<=4)comparePatch.Reset(compareScene-1);
            else for(int i=0;i<108;i++)comparePatch.paint[i]=(TourRows[compareScene-5][i/12]&(1<<(i%12)))!=0;
            int[] Render(Blueprint d,out int width)=>Loom.Preview(d,comparePatch,new Loom(d,compareSeason,phase).Sheet(0),out width);
            var before=Render(baseline,out int a);
            var after=Render(D,out int b);
            firstImage=Texture(before,a);lastImage=Texture(after,b);
            deltaCount=-1;
            if(a==b&&before.Length==after.Length)
            {
                deltaCount=0;
                for(int i=0;i<after.Length;i++)
                    if(before[i]!=after[i]){after[i]=0xff4289;deltaCount++;}
                    else if(after[i]>=0)after[i]=(after[i]&0xfcfcfc)>>2;
                differenceImage=Texture(after,b);
            }
            Array.Clear(repeatCells,0,108);repeatCount=0;
            for(int i=0;i<108;i++)
            {
                int id=FillAt(i);
                if(id<46||id>=56)continue;
                void Check(int j){if(FillAt(j)==id){repeatCells[i]=repeatCells[j]=true;repeatCount++;}}
                if(i%12!=0)Check(i-1);
                if(i>=12)Check(i-12);
            }
            compareRevision=revision;
        }
        void DragDivider(Rect bounds,ref float fraction)
        {
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive);
            float x=bounds.x+bounds.width*fraction;
            var hit=new Rect(x-9,bounds.y,18,bounds.height);
            EditorGUIUtility.AddCursorRect(hit,MouseCursor.ResizeHorizontal);
            if(e.type==EventType.MouseDown&&e.button==0&&hit.Contains(e.mousePosition)){GUIUtility.hotControl=id;e.Use();}
            if(GUIUtility.hotControl==id)
            {
                if(e.type==EventType.MouseDrag){fraction=Mathf.Clamp01((e.mousePosition.x-bounds.x)/bounds.width);Repaint();e.Use();}
                if(e.rawType==EventType.MouseUp)GUIUtility.hotControl=0;
            }
            EditorGUI.DrawRect(new Rect(x-1,bounds.y,2,bounds.height),Honey);
            PaintBox(new Rect(x-7,bounds.center.y-16,14,32),Honey,Back);
            EditorGUI.DrawRect(new Rect(x-1,bounds.center.y-7,2,14),Back);
        }
        void PreviewOverlays(Rect r)
        {
            float unit=r.width/(D.view==View.Isometric?11:12);
            Vector2 Location(int x,int y)=>r.position+(D.view==View.Isometric?new Vector2((x+y)*.5f,(11-x+y)*.25f):new Vector2(x,y))*unit;
            if(compareCollision||compareRepeat)for(int i=0;i<108;i++)
            {
                var box=new Rect(Location(i%12,i/12),Vector2.one*unit);
                if(compareCollision)DrawCollision(box,FillAt(i),0,-1);
                if(compareRepeat&&repeatCells[i]){Border(box,Honey,2);Label(box,"=",14,Chalk,true,TextAnchor.MiddleCenter);}
            }
            if(!compareActor)return;
            var feet=Location(actorX,actorY)+new Vector2(.5f,.9f)*unit;
            float u=unit*actorSize/16;
            void Block(int x,int y,int w,int h)=>EditorGUI.DrawRect(new Rect(feet.x+x*u,feet.y+y*u,w*u,h*u),ColorOf(actorInk));
            Block(-3,-16,6,5);Block(-4,-10,8,6);Block(-3,-4,2,4);Block(1,-4,2,4);Block(-1,-11,2,1);
        }
        void CompareStage(Rect area)
        {
            RenderComparison();
            float col=(area.width+4)/3;
            string[] modes={"Split","Side by side","Changed pixels"};
            for(int i=0;i<3;i++)if(KeyButton(new Rect(area.x+i*col,area.y,col-4,30),modes[i],compareMode==i))compareMode=i;
            bool side=compareMode==1||!differenceImage;
            var stage=new Rect(area.x,area.y+61,area.width,area.height-99);
            EditorGUI.DrawRect(stage,Back);
            MapTransform(stage,ref compareZoom,ref comparePan,.4f);
            void Draw(Rect box,Texture2D tex,bool current)
            {
                GUI.BeginGroup(box);
                float scale=Mathf.Min(box.width/tex.width,box.height/tex.height)*compareZoom;
                var rect=new Rect((box.width-tex.width*scale)/2,(box.height-tex.height*scale)/2,tex.width*scale,tex.height*scale);
                rect.position+=comparePan;GUI.DrawTexture(rect,tex);
                if(current)
                {
                    PreviewOverlays(rect);
                    if(!side&&compareMode==0)
                    {
                        var clip=new Rect(0,0,box.width*dividerPosition,box.height);
                        GUI.BeginGroup(clip);EditorGUI.DrawRect(clip,Back);GUI.DrawTexture(rect,firstImage);GUI.EndGroup();
                        DragDivider(new Rect(0,0,box.width,box.height),ref dividerPosition);
                    }
                }
                GUI.EndGroup();
            }
            var titleRow=new Rect(area.x,area.y+32,area.width/2-3,26);
            Label(titleRow,compareMode==2&&!side?"Pink = changed":baselineLabel,12,Honey,true);
            titleRow.x+=area.width/2;Label(titleRow,D.title,12,Aqua,true,TextAnchor.MiddleRight);
            if(side)
            {
                stage.width=(stage.width-6)/2;Draw(stage,firstImage,false);stage.x+=stage.width+6;Draw(stage,lastImage,true);
            }
            else Draw(stage,compareMode==2?differenceImage:lastImage,true);
            string info=deltaCount<0?"Different sizes or projections":deltaCount.ToString("N0")+" changed pixels";
            Label(new Rect(area.x,area.yMax-34,area.width-72,30),info+"   ·   "+renderedLight+"   ·   "+compareZoom.ToString("0.#")+"×",12,Faint);
            if(KeyButton(new Rect(area.xMax-67,area.yMax-33,67,30),"Fit")){compareZoom=1;comparePan=Vector2.zero;}
        }
        void CompareOptions()
        {
            Title("Compare designs");
            Note("Pin this set, edit it and return to compare frame 1 on the same map.");
            Row();
            if(Btn("Pin current set")){PinDesign(D,D.title);ShowNotification(new GUIContent("Comparison saved for this window"));}
            if(Btn("Edit design"))DeskHome();
            End();
            if(lastFieldDesign!=null&&Btn("Show changes since "+lastFieldName))
            {PinDesign(lastFieldDesign,"Before "+lastFieldName);compareMode=2;}
            if(Btn("Compare a saved version"))NavigateDesk(Projects);
            if(compareMode==0)dividerPosition=EditorGUILayout.Slider("Divider",dividerPosition,0,1);
            Title("Test environment");
            EditorGUI.BeginChangeCheck();
            var scenes=new System.Collections.Generic.List<string>{"Current map","Islands","Path","Hollow","Full terrain"};
            scenes.AddRange(TourNames);
            compareScene=Choose("Map",compareScene,scenes.ToArray());
            compareSeason=(Season)EditorGUILayout.EnumPopup("Season",compareSeason);
            compareLight=(LightPhase)EditorGUILayout.EnumPopup("Time of day",compareLight);
            cycleLight=Toggle("Cycle daylight",cycleLight);
            if(EditorGUI.EndChangeCheck())FreeCompare();
            if(reduceMotion&&cycleLight)Note("Turn off Reduce motion in Settings to cycle daylight.");
            compareZoom=EditorGUILayout.Slider("Zoom",compareZoom,.4f,12);
            Note("Scroll to zoom. Alt-drag to move. Maximize hides the controls.");
            Title("Current design");
            if(compareActor&&compareMode==0)Note("Move the divider left to see the player on the current side.");
            compareCollision=Toggle("Collisions",compareCollision);
            compareRepeat=Toggle("Mark repeats",compareRepeat);
            if(compareRepeat)Note(repeatCount+" neighboring pairs share a fill. Look for outlined squares with =.");
            compareActor=Toggle("Show player",compareActor);
            if(compareActor)
            {
                actorSize=EditorGUILayout.Slider("Height in tiles",actorSize,.5f,4);
                actorInk=InkField("Silhouette",actorInk);
                actorX=Slide("Column",actorX+1,1,12)-1;actorY=Slide("Row",actorY+1,1,9)-1;
            }
        }
    }
}
