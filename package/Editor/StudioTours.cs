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
        static readonly string[] TourNames={"Enchanted Forest","Volcanic Caverns","Frozen Kingdom","Tropical Islands","Underground Dungeon","Cyberpunk City","Autumn Village","Desert Ruins","Floating Islands","Isometric Garden"};
        static readonly string[] TourTips={"Fern clusters, moss and soft light","Lava channels and glowing rims","Snow caps over a frozen lake","Foam, surf and palms","Lanterns and stone passages","Neon circuits over metal","Maple groves and winding roads","Sunlit sandstone and erosion","Sloped landings and hanging roots","Flower beds and stepped walls"};
        static readonly int[] TourSource={48,8,4,0,36,84,29,20,62,15};
        static readonly int[] TourMotif={8,24,25,35,48,51,38,15,12,5};
        static readonly int[][] TourRows={
            new[]{240,1016,2046,1822,3838,1016,476,30,0},
            new[]{3903,3871,1927,390,454,3982,3614,318,831},
            new[]{0,504,1020,2046,1806,1998,1020,504,48},
            new[]{0,28,1086,1790,2044,2032,928,448,0},
            new[]{0,1918,1638,2046,204,2046,1638,1918,0},
            new[]{819,819,4095,1638,1638,4095,204,4095,204},
            new[]{24,1560,2046,126,96,4080,792,798,6},
            new[]{0,2046,1026,1530,1338,1530,1026,2046,0},
            new[]{0,0,1792,0,112,0,15,3840,0},
            new[]{96,504,1020,1998,1926,1998,1020,504,96}};
        int pickedTour;
        internal static void Tour(StudioDesign target,int index)
        {
            var d=target.design=Library.Preset(TourSource[index]);d.title=TourNames[index];d.size=24;
            d.seed=819+index*373;d.speedVariation=8;
            target.map=new Patch();
            for(int i=0;i<108;i++)target.map.paint[i]=(TourRows[index][i/12]&(1<<(i%12)))!=0;
            var deco=d.Find(PartType.Decoration);deco.choice=TourMotif[index]*6;
            deco.colors=Pigment.Ramp(Library.MotifColor(deco.choice));deco.scale=77;deco.density=index==9?80:40;
            d.relief=new Relief{enabled=true,light=48,azimuth=225,depth=3};
            switch(index)
            {
                case 0:d.relief.turf=85;d.relief.blend=28;d.relief.biome=12;d.tools.weather.enabled=true;d.tools.weather.moss=25;break;
                case 1:d.animate=true;d.effect=9;d.tools.lighting=true;d.relief.weathering=40;break;
                case 2:d.relief.snow=96;d.tools.weather.enabled=true;d.tools.weather.glow=22;break;
                case 3:d.Find(PartType.Edge).choice=12;d.Find(PartType.Edge).colors=Pigment.Ramp(0xb2f4e5);d.effect=21;break;
                case 4:d.Find(PartType.Wall).width=7;d.Find(PartType.Wall).choice=1;d.relief.depth=6;break;
                case 5:d.Find(PartType.Edge).colors=Pigment.Ramp(0xfa4fa1);d.animate=true;d.effect=36;d.tools.lighting=true;break;
                case 6:d.temperature=28;deco.colors=Pigment.Ramp(0xf46f37);break;
                case 7:d.relief.weathering=44;d.relief.depth=5;break;
                case 8:d.relief.ramps=true;d.relief.turf=78;d.tools.platform.enabled=d.tools.platform.autoCollider=true;
                    d.tools.platform.roots=6;d.tools.platform.thickness=17;break;
                case 9:d.elevation=3;d.relief.turf=26;break;
            }
            d.Accept();
        }
        Texture2D TourCard(int i)
        {
            int key=32000+i;
            if(tiles.TryGetValue(key,out var art)&&art)return art;
            var s=CreateInstance<StudioDesign>();
            try
            {
                Tour(s,i);var pixels=Loom.Preview(s.design,s.map,new Loom(s.design).Sheet(0),out int width);
                return tiles[key]=Texture(pixels,width);
            }
            finally{DestroyImmediate(s);}
        }
        void ExampleStage(Rect a)
        {
            StageCaption(a,"Example worlds","Choose a design to explore or build a Unity scene.");
            var area=new Rect(a.x,a.y+50,a.width,a.height-50);
            float stride=(a.width-16)/2,height=stride*.58f+34;
            deskScroll=GUI.BeginScrollView(area,deskScroll,new Rect(0,0,a.width-16,height*5));
            for(int i=0;i<10;i++)
            {
                var r=new Rect(i%2*stride,i/2*height,stride-6,height-7);
                if(Activate(r,TourTips[i])){pickedTour=i;deskControls=true;panelScroll=Vector2.zero;}
                PaintBox(r,Back,pickedTour==i?Aqua:Rule);
                GUI.DrawTexture(new Rect(r.x+4,r.y+4,r.width-8,r.height-34),TourCard(i),ScaleMode.ScaleToFit);
                Label(new Rect(r.x+7,r.yMax-29,r.width-12,25),TourNames[i],stride<190?11:13,pickedTour==i?Aqua:Chalk,true);
            }
            GUI.EndScrollView();
        }
        void ShowcaseOptions()
        {
            Title(TourNames[pickedTour]);Note(TourTips[pickedTour]);
            GUI.DrawTexture(GUILayoutUtility.GetRect(50,215,GUILayout.ExpandWidth(true)),TourCard(pickedTour),ScaleMode.ScaleToFit);
            if(Btn("Open editable copy",Height(32))&&ConfirmCanvas())
            {
                Checkpoint("Before example");Undo.RegisterCompleteObjectUndo(draft,"Open example");
                draft.physicsMaterial=null;draft.prop=null;draft.particles=null;draft.stepSound=null;
                Tour(draft,pickedTour);ResetPanels();BackToDesign();ResumeAdvanced();GoTab(0);view=0;advancedControls=false;GUIUtility.ExitGUI();
            }
            Note("Your current Advanced design gets a checkpoint. Classic stays separate.");
            Title("Example installer");
            installMask=EditorGUILayout.MaskField("Designs",installMask,TourNames);
            if(Btn("Select this example"))installMask=1<<pickedTour;
            using(new EditorGUI.DisabledScope((installMask&1023)==0))
                if(Btn("Install selected designs…"))Run(()=>{string folder=Parent();if(folder!=null)InstallExamples(folder,installMask);});
            Note("Creates editable design assets in a new folder. Open them from Projects.");
            Title("Scenes and palettes");
            if(Btn("Build Unity scene and palette"))Run(()=>BuildTours(pickedTour));
            if(Btn("Build all ten scenes…"))Run(()=>BuildTours(-1));
            Note("Builds into a new folder in Assets. Double-click a saved scene to explore it.");
        }
        void BuildTours(int pick)
        {
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
                if(string.IsNullOrEmpty(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).path))
                {
                    EditorUtility.DisplayDialog("Save your scene first","Save the untitled scene in Unity before building a second scene alongside it.","Close");return;
                }
            var root=Parent();if(root==null)return;
            var dir=Folder(root,"Tilekin Worlds");
            try
            {
                for(int i=0;i<10;i++)if(pick<0||pick==i)
                {
                    if(EditorUtility.DisplayCancelableProgressBar("Building example",TourNames[i],pick<0?i/10f:0))break;
                    CreateTourScene(i,dir);
                }
            }
            finally{EditorUtility.ClearProgressBar();EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(dir));}
        }
        public static string CreateTourScene(int index,string parent)
        {
            var design=CreateInstance<StudioDesign>();
            var previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var scene=default(UnityEngine.SceneManagement.Scene);
            try
            {
                Tour(design,index);
                string dir=StudioBuild(design,parent);
                string prefix=dir+"/"+Path.GetFileName(dir);
                scene=UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,UnityEditor.SceneManagement.NewSceneMode.Additive);
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefix+" Sample.prefab");
                PrefabUtility.InstantiatePrefab(prefab,scene);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
                var camera=new GameObject("Main Camera",typeof(Camera)).GetComponent<Camera>();
                camera.tag="MainCamera";camera.orthographic=true;camera.orthographicSize=6.2f;
                camera.backgroundColor=ColorOf(0x1d2d44);camera.clearFlags=CameraClearFlags.SolidColor;
                camera.transform.position=index==9?new Vector3(.75f,5.25f,-10):new Vector3(6,4.5f,-10);
                if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,prefix+".unity"))throw new IOException("Scene save failed.");
                return prefix;
            }
            finally
            {
                if(previous.IsValid())UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
                if(scene.IsValid())UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene,true);
                DestroyImmediate(design);
            }
        }
        void ReliefControls()
        {
            Title("Exposed terrain");
            var r=D.relief??=new Relief();
            r.enabled=Explain("Shape and light",r.enabled,Toggle("Shape and light",r.enabled));
            if(r.enabled)
            {
                r.turf=Explain("Grass cover",r.turf,Slide("Grass cover",r.turf,0,100));r.snow=Explain("Snow caps",r.snow,Slide("Snow caps",r.snow,0,100));
                r.weathering=Explain("Erosion",r.weathering,Slide("Erosion",r.weathering,0,100));r.depth=Explain("Cliff depth",r.depth,Slide("Cliff depth",r.depth,0,D.size));
                r.light=Explain("Sun strength",r.light,Slide("Sun strength",r.light,0,100));r.azimuth=Explain("Sun angle",r.azimuth,Slide("Sun angle",r.azimuth,0,359));
                r.biome=Explain("Blend with",r.biome,Choose("Blend with",r.biome,Library.Families));r.blend=Explain("Blend amount",r.blend,Slide("Blend amount",r.blend,0,100));
                if(D.view==View.Platformer)
                {
                    r.ramps=Explain("End slopes",r.ramps,Toggle("End slopes",r.ramps));
                    if(r.ramps&&Btn("Trace slopes for collisions")){W.platform.autoCollider=true;W.platform.enabled=true;W.platform.slope=0;}
                }
                if(Btn("Match decorations to terrain"))
                {
                    var p=D.Find(PartType.Decoration);
                    if(p!=null&&p.locked){ShowNotification(new GUIContent("Unlock the decoration layer first"));return;}
                    var next=Library.Preset(D.biome*4).Find(PartType.Decoration);
                    if(p==null)D.parts.Add(next);else D.parts[D.parts.IndexOf(p)]=next;
                    next.placement=D.view==View.Platformer?Placement.Top:Placement.Interior;
                }
                if(Btn("Blend selected surfaces"))
                {
                    if(W.surfaces.Count>6){ShowNotification(new GUIContent("Remove a material before adding a pair"));return;}
                    AddSurface(W,new Bitmap(D.size,new Loom(D).Tile(46,0)){name=D.title});
                    var b=Library.Preset(r.biome*4);b.size=D.size;b.Find(PartType.Surface).choice=r.biome*6;
                    b.Find(PartType.Surface).colors=Pigment.Ramp(Library.Mid[r.biome]);
                    AddSurface(W,new Bitmap(D.size,new Loom(b).Tile(46,0)){name=Library.Families[r.biome]});
                    W.joins.Last().edge=BorderJoin.Fade;W.joins.Last().amount=Math.Max(10,r.blend);
                }
            }
            if(Btn("Inspect connections"))NavigateDesk(RuleDesk);
            Title("Transition palette");
        }
    }
}
