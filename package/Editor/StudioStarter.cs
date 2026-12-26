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
        const int StartDesk=13,VariationDesk=14,QualityDesk=15,LooksDesk=16,SafetyDesk=17;
        int startStep,gameKind,startSize=1,startBiome;
        string projectTitle="",shortcutQuery="";
        bool startRules=true,startMotion=true,starterStill;
        double nextStarter;
        Blueprint starter;
        Patch startMap;
        static readonly string[] GameTypes={"Adventure","Roads","Platformer","Isometric"};
        static readonly string[] StartHints={"Connected islands and caves","Bends, junctions and crossings","Side view with solid ledges","Diamond tiles with depth"};
        void RefreshStarter()
        {
            starter=Library.Preset(startBiome*4+gameKind);
            starter.size=Library.Sizes[startSize];starter.animate=startMotion;
            if(gameKind==2)starter.collision=Collision.Grid;
            starter.rules.omit=!startRules;starter.Accept();
            startMap=new Patch();startMap.Reset(gameKind==1?1:0);
            if(gameKind==2)
                for(int i=0;i<108;i++)startMap.paint[i]=i/12>=7||i/12==4&&i%12>=2&&i%12<=5||i/12==2&&i%12>7;
            ClearThumbs();FreeCards();Repaint();
        }
        static Texture2D MapCard(Blueprint b,Patch area,int f=0)
        {
            var pixels=Loom.Preview(b,area,new Loom(b).Sheet(f),out int width);
            return Texture(pixels,width);
        }
        void StarterStage(Rect a)
        {
            StageCaption(a,GameTypes[gameKind]+"   /   "+Library.Biomes[startBiome],StartHints[gameKind]);
            int f=reduceMotion||starterStill?0:(int)(EditorApplication.timeSinceStartup*starter.fps)%starter.Frames;
            var r=new Rect(a.x,a.y+53,a.width,a.height-100);
            EditorGUI.DrawRect(r,Back);
            GUI.DrawTexture(r,Thumb(81000+f,()=>MapCard(starter,startMap,f)),ScaleMode.ScaleToFit);
            Label(new Rect(a.x,a.yMax-36,a.width-95,32),starter.size+" px   ·   "+starter.Frames+" frames   ·   "+(startRules?"Rule Tile":"Fixed pieces"),12,Faint);
            if(!reduceMotion&&starter.Frames>1&&KeyButton(new Rect(a.xMax-90,a.yMax-36,90,32),starterStill?"Play":"Pause"))starterStill=!starterStill;
        }
        void StartFromExample(bool export)
        {
            if(hasDraft&&!EditorUtility.DisplayDialog("Start a new Advanced project?","Your existing draft will be saved in Projects → History. Classic stays unchanged.","Save and start","Cancel"))return;
            if(hasDraft)Checkpoint("Before new project");
            Undo.RegisterCompleteObjectUndo(draft,"New Tilekin project");
            draft.design=starter;draft.map=startMap;
            if(!string.IsNullOrWhiteSpace(projectTitle))D.title=projectTitle.Trim();
            draft.physicsMaterial=null;draft.particles=null;draft.stepSound=null;draft.prop=null;
            BackToDesign();ResetPanels();OpenAdvanced();DismissWelcome();SaveWorkspace();
            if(export){StartAssistant();destination=0;standard=false;namePattern="{name}";GoAssistant(0);}
            else if(!hideExamples&&!EditorPrefs.GetBool(Pref("firstLayers")))ShowNotification(new GUIContent("Choose a layer, then try Tools → Quality check"));
            EditorPrefs.SetBool(Pref("firstLayers"),true);
        }
        void StarterOptions()
        {
            Title((startStep+1)+" of 3   /   "+new[]{"Choose a game type","Make it yours","Review your set"}[startStep]);
            var line=GUILayoutUtility.GetRect(1,4,GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(line,Rule);line.width*=(startStep+1)/3f;EditorGUI.DrawRect(line,Aqua);
            GUILayout.Space(10);
            if(startStep==0)
            {
                float rowHeight=TabWidth<820?54:66;
                for(int i=0;i<4;i++)
                {
                    var r=GUILayoutUtility.GetRect(1,rowHeight,GUILayout.ExpandWidth(true));
                    if(KeyButton(r,"",i==gameKind,StartHints[i]))
                    {
                        gameKind=i;startSize=i==3?3:1;startBiome=new[]{0,2,1,3}[i];RefreshStarter();
                    }
                    GUI.DrawTexture(new Rect(r.x+9,r.y+5,rowHeight-10,rowHeight-10),SetIcon(new[]{0,2,1,3}[i],i),ScaleMode.ScaleToFit);
                    Label(new Rect(r.x+74,r.y+4,r.width-80,24),GameTypes[i],14,i==gameKind?Aqua:Chalk,true);
                    Label(new Rect(r.x+74,r.y+26,r.width-80,23),StartHints[i],12,Faint);
                    GUILayout.Space(5);
                }
                if(!hideExamples&&!EditorPrefs.GetBool(Pref("firstPalette")))Note("Start with the suggested size. You can change it in the next step.");
            }
            if(startStep==1)
            {
                EditorGUI.BeginChangeCheck();
                startSize=Choose("Tile size",startSize,Library.Sizes.Select(v=>v+" px").ToArray());
                startBiome=Choose("Material",startBiome,Library.Biomes);
                startRules=Toggle("Include Rule Tile",startRules);
                startMotion=Toggle("Animate",startMotion);
                if(EditorGUI.EndChangeCheck())RefreshStarter();
                Note("A Rule Tile chooses a matching corner or edge as you paint. Motion depends on the material.");
            }
            if(startStep==2)
            {
                projectTitle=EditorGUILayout.TextField("Project name",projectTitle);
                Note("Leave blank to use "+starter.title+".");
                Title(starter.size+" px   /   "+starter.parts.Count+" layers");
                Note("Explore Layers to see how the example was made. For a first palette, follow the export steps, then paint on a Tilemap.");
                if(hasDraft)Note("Your current Advanced draft will be checkpointed. Classic stays unchanged.");
            }
        }
        void StarterFooter()
        {
            GUILayout.Space(5);
            if(startStep==2)
            {
                if(Primary("Create and edit layers")){Run(()=>StartFromExample(false));GUIUtility.ExitGUI();}
            }
            Row();
            if(startStep>0&&Btn("Back",Width(75),Height(32))){startStep--;panelScroll=Vector2.zero;GUIUtility.ExitGUI();}
            if(startStep==2&&Btn("Create and guide my export",Height(32))){Run(()=>StartFromExample(true));GUIUtility.ExitGUI();}
            if(startStep<2&&Primary(startStep==0?"Customize   ›":"Review   ›")){startStep++;panelScroll=Vector2.zero;GUIUtility.ExitGUI();}
            End();
        }
    }
}
