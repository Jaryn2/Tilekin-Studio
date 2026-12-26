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
        int actorSkin,viewRatio,levelSeed=12,drops=88;
        bool arc,cameraTour,snapCamera,hills=true,capturingPlay,recordGif;
        float travelSpeed=.5f,parallax=1;
        string capturePath;
        double recordNext;
        Vector2 captureOrigin;
        Rect frameArea;
        int recordWidth,recordHeight;
        readonly List<int[]> movie=new List<int[]>();
        Rect CameraFrame(Rect r)
        {
            if(viewRatio==0)return r;
            float ratio=new[]{1f,16f/9,4f/3,1f,9f/16}[viewRatio];
            float w=Mathf.Min(r.width,r.height*ratio);
            return new Rect(r.center.x-w/2,r.center.y-w/ratio/2,w,w/ratio);
        }
        void DrawArc(Func<float,float,float,float,Rect> place)
        {
            float startY=ay;
            for(float t=0;t<2*jumpPower/21f;t+=.045f)
            {
                float x=ax+t*walkSpeed,y=startY-jumpPower*t+10.5f*t*t;
                if(!Fits(x,y))break;
                EditorGUI.DrawRect(place(x,y-.08f,.09f,.09f),Honey);
            }
        }
        void GenerateRun()
        {
            SaveMapStep();
            var rng=new System.Random(levelSeed);
            var m=new TestMap{w=40,h=12,bits=new bool[480]};
            int floor=7;
            for(int x=0;x<m.w;x++)
            {
                if(x%4==0)floor=Mathf.Clamp(floor+rng.Next(-1,2),4,9);
                for(int y=0;y<m.h;y++)
                    m.bits[x+y*m.w]=side?y>=floor&&x%10!=7:Math.Abs(y-floor)<=1+rng.Next(0,3);
            }
            LoadTest(m);Spawn();follow=true;zoomPlay=2.6f;
        }
        void PlayCameraOptions()
        {
            Title("Preview camera");
            actorSkin=Choose("Character",actorSkin,new[]{"Explorer","Robot","Fox"});
            viewRatio=Choose("Frame",viewRatio,new[]{"Fit panel","16 × 9   ·   720p","4 × 3   ·   480p","Square","9 × 16   ·   Phone"});
            snapCamera=Toggle("Pixel snap",snapCamera);
            if(side)
            {
                arc=Toggle("Jump guide",arc);
                hills=Toggle("Hills",hills);
                if(hills)parallax=EditorGUILayout.Slider("Parallax",parallax,0,3);
            }
            using(new EditorGUI.DisabledScope(reduceMotion))cameraTour=Toggle("Camera sweep",cameraTour);
            if(cameraTour&&!reduceMotion)travelSpeed=EditorGUILayout.Slider("Sweep speed",travelSpeed,.1f,2);
            levelSeed=EditorGUILayout.IntField("Level seed",levelSeed);
            if(Btn("Generate test level",Height(28)))GenerateRun();
            Note("Preview only. Undo generated terrain in Map. Frame presets set the aspect ratio.");
            if(capturePath==null)
            {
                Row();
                if(Btn("Save PNG",Height(28)))BeginCapture(false);
                if(Btn("Record 2 s GIF",Height(28)))BeginCapture(true);
                End();
            }
            else if(Btn("Cancel capture   ·   "+movie.Count+"/16"))StopCapture();
        }
        void BeginCapture(bool gif)
        {
            string path=EditorUtility.SaveFilePanel("Capture playtest","",SafeName(D.title)+" Preview",gif?"gif":"png");
            if(path=="")return;
            StopCapture();recordGif=gif;capturePath=path;recordNext=EditorApplication.timeSinceStartup+.2;
            deskControls=false;Repaint();GUIUtility.ExitGUI();
        }
        void StopCapture(){capturePath=null;movie.Clear();capturingPlay=false;}
        // Capture only this editor's preview. Never read the desktop or other windows.
        void CapturePlay()
        {
            var p=EditorGUIUtility.pixelsPerPoint;
            int w=Mathf.RoundToInt(position.width*p),h=Mathf.RoundToInt(position.height*p);
            var previous=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24);
            Texture2D image=null;
            try
            {
                RenderTexture.active=rt;captureOrigin=GUIUtility.GUIToScreenPoint(Vector2.zero);
                frameArea=default;capturingPlay=true;GL.Clear(true,true,Color.black);
                GL.PushMatrix();GL.LoadPixelMatrix(0,w,h,0);
                try{PaintWindow();}finally{GL.PopMatrix();}
                if(frameArea.width<1||frameArea.xMin<0||frameArea.xMax>w+1||frameArea.yMax>h+1||frameArea.yMin<0)
                    throw new IOException("Show the full preview and try again.");
                int fw=Mathf.FloorToInt(frameArea.width),fh=Mathf.FloorToInt(frameArea.height);
                image=new Texture2D(fw,fh,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(Mathf.Floor(frameArea.x),h-Mathf.Floor(frameArea.y)-fh,fw,fh),0,0);
                image.Apply();
                RenderTexture.active=previous;
                GUI.DrawTexture(new Rect(0,0,position.width,position.height),rt);
                if(!recordGif)File.WriteAllBytes(capturePath,image.EncodeToPNG());
                else
                {
                    float scale=Mathf.Min(1,480f/Math.Max(fw,fh));
                    int xSize=Math.Max(1,(int)(fw*scale)),ySize=Math.Max(1,(int)(fh*scale));
                    if(movie.Count!=0&&(xSize!=recordWidth||ySize!=recordHeight))throw new IOException("Keep the preview size fixed while recording.");
                    recordWidth=xSize;recordHeight=ySize;
                    var source=image.GetPixels32();var pixels=new int[xSize*ySize];
                    for(int y=0;y<ySize;y++)for(int x=0;x<xSize;x++)
                    {
                        var c=source[(fh-1-y*fh/ySize)*fw+x*fw/xSize];
                        pixels[y*xSize+x]=(c.r<<16)|(c.g<<8)|c.b;
                    }
                    movie.Add(pixels);recordNext=EditorApplication.timeSinceStartup+.125;
                    if(movie.Count<16)return;
                    File.WriteAllBytes(capturePath,TileGif.Frames(xSize,ySize,8,Enumerable.Range(0,16).ToArray(),i=>movie[i]));
                }
                StopCapture();ShowNotification(new GUIContent("Preview saved"));
            }
            catch(Exception error){StopCapture();ShowNotification(new GUIContent(error.Message));}
            finally
            {
                capturingPlay=false;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);
                if(image)DestroyImmediate(image);
            }
        }
    }
}
