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
        bool side,playStop,lift,ride,grounded,showBounds,follow=true,jump;
        int sky,weather;
        float ax,ay,vy,age,zoomPlay=1,personW=.55f,personH=.92f,jumpPower=8,walkSpeed=4,panX,panY;
        double lastStep;
        readonly HashSet<KeyCode> held=new HashSet<KeyCode>();
        float LiftX=>testMap.w*.5f+Mathf.Sin(age*1.6f)*Mathf.Min(testMap.w*.28f,4);
        float LiftY=>testMap.h*.53f;
        void StartPlay()
        {
            side=D.view==View.Platformer;playStop=false;held.Clear();jump=false;
            lastStep=EditorApplication.timeSinceStartup;age=0;Spawn();
        }
        void Spawn()
        {
            var m=testMap;
            int k=Array.FindIndex(m.bits,v=>v);
            if(side)
            {
                k=Enumerable.Range(0,m.bits.Length).Where(i=>m.bits[i]&&(i<m.w||!m.bits[i-m.w]))
                    .OrderBy(i=>i%m.w).ThenByDescending(i=>i/m.w).DefaultIfEmpty(0).First();
            }
            if(k<0)k=0;
            ax=k%m.w+.5f;ay=k/m.w+(side?-.03f:.95f);
            vy=0;ride=grounded=false;panX=panY=0;
        }
        bool HandlePlay(Event e)
        {
            if(e.type!=EventType.KeyDown&&e.type!=EventType.KeyUp)return false;
            switch(e.keyCode)
            {
                case KeyCode.A:case KeyCode.D:case KeyCode.W:case KeyCode.S:case KeyCode.LeftArrow:
                case KeyCode.RightArrow:case KeyCode.UpArrow:case KeyCode.DownArrow:case KeyCode.Space:case KeyCode.R:
                    if(e.type==EventType.KeyUp)held.Remove(e.keyCode);
                    else if(held.Add(e.keyCode))
                    {
                        if(e.keyCode==KeyCode.Space){jump=true;LessonAction(JumpPlayer);}
                        if(e.keyCode==KeyCode.A||e.keyCode==KeyCode.D||e.keyCode==KeyCode.LeftArrow||e.keyCode==KeyCode.RightArrow)
                            LessonAction(RunPlayer);
                        if(e.keyCode==KeyCode.R)Spawn();
                    }
                    e.Use();return true;
            }
            return false;
        }
        bool Land(int x,int y)=>x>=0&&x<testMap.w&&y>=0&&y<testMap.h&&testMap.bits[x+y*testMap.w];
        float FloorAt(float x,int y)
        {
            int col=Mathf.FloorToInt(x);
            if(!Land(col,y))return float.PositiveInfinity;
            int slope=D.relief?.Rise(StudioEditing.Neighbors(testMap.bits,testMap.w,testMap.h,col,y))??0;
            if(D.view!=View.Platformer)return y;
            if(slope!=0)return y+(slope>0?1-(x-col):x-col);
            int p=W.platform.enabled&&!Land(col,y-1)?W.platform.slope:0;
            return y+(p>0?1-(x-col):x-col)*Math.Abs(p)/100f;
        }
        bool Fits(float x,float y)
        {
            float half=personW*.5f;
            if(x<half||x>testMap.w-half)return false;
            if(!side)
            {
                for(int row=Mathf.FloorToInt(y-.21f);row<=Mathf.FloorToInt(y);row++)
                    for(int col=Mathf.FloorToInt(x-half);col<=Mathf.FloorToInt(x+half);col++)if(!Land(col,row))return false;
                return true;
            }
            for(int row=Mathf.FloorToInt(y-personH+.002f);row<=Mathf.FloorToInt(y-.002f);row++)
                for(int i=-1;i<=1;i++)if(FloorAt(x+i*half,row)<y-.002f)return false;
            return true;
        }
        void StepPlay(float dt,float dx,float dy)
        {
            float last=LiftX;age+=dt;
            float nx=ax+dx*dt*walkSpeed+(ride&&lift?LiftX-last:0);
            if(Fits(nx,ay))ax=nx;
            else if(side&&grounded&&Fits(nx,ay-.09f)){ax=nx;ay-=.09f;}
            if(!side){float y=ay+dy*walkSpeed*dt;if(Fits(ax,y))ay=y;return;}
            if(jump&&grounded){vy=-jumpPower;grounded=ride=false;}
            jump=false;vy=Math.Min(14,vy+21*dt);
            float dest=ay+vy*dt;
            float surface=float.PositiveInfinity;
            if(vy>=0)
            {
                for(int y=Mathf.FloorToInt(ay-.01f);y<=Mathf.FloorToInt(dest+.12f);y++)
                    for(int i=-1;i<=1;i++)
                    {
                        float top=FloorAt(ax+i*.5f*personW,y);
                        if(top>=ay-.01f)surface=Math.Min(surface,top);
                    }
                if(lift&&Math.Abs(LiftX-ax)<1.15f&&ay<=LiftY+.01f)surface=Math.Min(LiftY,surface);
            }
            if(surface<=dest+(grounded?.095f:0))
            {ay=surface;vy=0;grounded=true;ride=lift&&surface==LiftY;}
            else
            {
                if(Fits(ax,dest))ay=dest;
                else if(vy<0)vy=0;
                grounded=ride=false;
            }
            if(ay>testMap.h+2)Spawn();
        }
        void TickPlay()
        {
            if(testMap==null)return;
            double now=EditorApplication.timeSinceStartup;
            if(now-lastStep<1.0/(performance==0?20:60))return;
            float dt=Mathf.Min(.1f,(float)(now-lastStep));lastStep=now;
            if(playStop||focusedWindow!=this){held.Clear();return;}
            bool Key(KeyCode k,KeyCode alt)=>held.Contains(k)||held.Contains(alt);
            var dir=new Vector2((Key(KeyCode.D,KeyCode.RightArrow)?1:0)-(Key(KeyCode.A,KeyCode.LeftArrow)?1:0),
                side?0:(Key(KeyCode.S,KeyCode.DownArrow)?1:0)-(Key(KeyCode.W,KeyCode.UpArrow)?1:0)).normalized;
            int steps=Mathf.CeilToInt(dt*120);
            for(int i=0;i<steps;i++)StepPlay(dt/steps,dir.x,dir.y);
            if(times?.Length>0&&!reduceMotion)frame=times[(int)(age*D.fps)%times.Length];
            Repaint();
        }
        void PlayStage(Rect a)
        {
            StageCaption(a,side?"Platform run":"Top-down walk",side?"WASD or arrows   ·   Space jumps   ·   R resets":"WASD or arrows   ·   R resets");
            var box=new Rect(a.x,a.y+51,a.width,a.height-90);
            box=CameraFrame(box);
            if(Event.current.type==EventType.Repaint&&capturingPlay)frameArea=new Rect((GUIUtility.GUIToScreenPoint(box.position)-captureOrigin)*EditorGUIUtility.pixelsPerPoint,box.size*DisplayScale*EditorGUIUtility.pixelsPerPoint);
            Spotlight(RunPlayer,box);Spotlight(JumpPlayer,box);
            var e=Event.current;
            if(e.type==EventType.MouseDown&&box.Contains(e.mousePosition))GUI.FocusControl(null);
            if(e.type==EventType.ScrollWheel&&box.Contains(e.mousePosition)){zoomPlay=Mathf.Clamp(zoomPlay*Mathf.Pow(1.1f,-e.delta.y),.6f,4);e.Use();}
            if(e.type==EventType.MouseDrag&&box.Contains(e.mousePosition)&&e.alt){panX+=e.delta.x;panY+=e.delta.y;e.Use();}
            GUI.BeginGroup(box);
            int w=testMap.w,h=testMap.h;
            float u=Mathf.Max(6,Mathf.Min(box.width/w,box.height/h)*zoomPlay);
            if(snapCamera)u=Math.Max(1,Mathf.Round(u/D.size))*D.size;
            float Camera(float extent,float target,float size)=>extent*u<=size||!follow?(size-extent*u)/2:Mathf.Clamp(size/2-target*u,size-extent*u,0);
            float ox=Camera(w,ax,box.width)+panX,oy=Camera(h,ay,box.height)+panY;
            if(cameraTour&&!reduceMotion)ox=(box.width-w*u)*(.5f-.5f*Mathf.Cos(age*travelSpeed));
            if(snapCamera){ox=Mathf.Round(ox);oy=Mathf.Round(oy);}
            Rect Place(float x,float y,float width,float height)=>new Rect(ox+x*u,oy+y*u,width*u,height*u);
            var bg=new Rect(0,0,box.width,box.height);
            EditorGUI.DrawRect(bg,ColorOf(side?0x639fca:0x122338));
            if(side&&hills)
            {
                for(int k=0;k<3;k++)for(int i=0;i<box.width/6+1;i++)
                {
                    float v=.57f+.15f*k+.1f*Mathf.Sin(i*.16f+k+ox*.001f*parallax)+.035f*Mathf.Sin(i*.37f+ox*.003f*parallax);
                    EditorGUI.DrawRect(new Rect(i*6,v*box.height,6,box.height),ColorOf(new[]{0x5386ae,0x426287,0x354863}[k]));
                }
            }
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                var r=Place(x,y,1,1);if(!bg.Overlaps(r))continue;
                int id=TestCell(x,y,out _);
                if(id>=56&&!D.HasBackground)continue;
                GUI.DrawTextureWithTexCoords(r,sheets[frame],SheetUV(id));
                if(showBounds&&id<56)Border(r,Honey);
            }
            if(lift&&side)PaintBox(Place(LiftX-1.15f,LiftY,2.3f,.19f),Honey,Back);
            float dusk=sky==0?0:sky==1?.32f:sky==2?.65f:reduceMotion?.35f:.35f+.3f*Mathf.Cos(age*.45f);
            EditorGUI.DrawRect(bg,new Color(.06f,.07f,.28f,dusk));
            if(weather>0)for(int i=0;i<drops;i++)
            {
                float t=reduceMotion?0:age;
                float x=Mathf.Repeat(i*53+Mathf.Sin(i+t)*8,box.width),y=Mathf.Repeat(i*149+t*(weather==1?215:36),box.height);
                EditorGUI.DrawRect(new Rect(x,y,weather==1?1:3,weather==1?10:3),new Color(1,1,1,.73f));
            }
            var player=Place(ax-personW/2,ay-personH,personW,personH);
            if(side&&arc)DrawArc(Place);
            GUI.DrawTexture(player,Glyph(actorSkin==0?23:25+actorSkin),ScaleMode.StretchToFill);
            if(showBounds)Border(player,Color.white);
            GUI.EndGroup();
            RowPlay(a);
        }
        void RowPlay(Rect a)
        {
            float y=a.yMax-32;
            if(KeyButton(new Rect(a.x,y,90,30),playStop?"Resume":"Pause"))playStop=!playStop;
            var reset=new Rect(a.x+94,y,80,30);
            var edit=new Rect(a.xMax-110,y,110,30);
            Spotlight(ResetPlayer,reset);Spotlight(EditLevel,edit);
            if(KeyButton(reset,"Reset")){Spawn();LessonAction(ResetPlayer);}
            if(KeyButton(edit,"Edit map",false,"Return to your layout",Jade))
            {LessonAction(EditLevel);NavigateDesk(Sandbox);}
        }
        void PlayOptions()
        {
            PlayCameraOptions();Title("Movement");
            bool mode=Choose("Mode",side?1:0,new[]{"Top-down","Platformer"})==1;
            if(mode!=side){side=mode;Spawn();}
            Note(side?"Walk on filled cells. A jump uses gravity and the slope under your feet.":"Filled cells are walkable. Your feet stop at their edges.");
            personW=EditorGUILayout.Slider("Width in tiles",personW,.2f,.94f);
            personH=EditorGUILayout.Slider("Height in tiles",personH,.4f,2.2f);
            walkSpeed=EditorGUILayout.Slider("Move speed",walkSpeed,1,10);
            if(side){jumpPower=EditorGUILayout.Slider("Jump velocity",jumpPower,3,14);lift=Toggle("Moving platform",lift);}
            showBounds=Toggle("Show bounds",showBounds);
            Title("Camera and weather");
            follow=Toggle("Follow player",follow);zoomPlay=EditorGUILayout.Slider("Zoom",zoomPlay,.6f,4);
            sky=Choose("Light",sky,new[]{"Day","Dusk","Night","Cycle"});
            weather=Choose("Weather",weather,new[]{"Clear","Rain","Snow"});
            if(weather!=0)drops=EditorGUILayout.IntSlider("Density",drops,8,180);
            Note("Scroll to zoom. Alt-drag to pan. This square test grid uses local collisions. Test your final colliders in Unity.");
            if(!testMap.bits.Any(v=>v))Note("The map is empty. Use Edit map to add land.");
            if(Btn("Read current sample")){testMap=null;InitMap(false);Spawn();}
        }
    }
}
