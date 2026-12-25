using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        static void AddSurface(Workshop s,Bitmap b)
        {
            int count=s.surfaces.Count;
            for(int i=0;i<count;i++)s.joins.Add(new PairRule{a=i,b=count});
            s.surfaces.Add(b);
        }
        internal static void CoastalSet(Blueprint design)
        {
            int[] ids={0,7,5,4,13};
            var s=design.tools;
            s.surfaces.Clear();s.joins.Clear();
            foreach(int k in ids)
            {
                var d=ArtDirection.Blank(design.size);d.look.enabled=false;
                var surface=Library.New(PartType.Surface,6*k);
                d.parts.Clear();d.parts.Add(surface);
                AddSurface(s,new Bitmap(d.size,new Loom(d).Tile(46,0)){name=Library.Families[k]});
            }
            foreach(var r in s.joins)r.edge=r.b==4 ?
                r.a==1?BorderJoin.Mud:r.a==3?BorderJoin.WetRock:BorderJoin.Foam :
                r.a==0&&r.b==3?BorderJoin.Moss:r.b==2?BorderJoin.Fade:BorderJoin.Scatter;
        }
        void JoinPanel()
        {
            ReliefControls();

            Note("Paint these brushes together on one rectangular Tilemap. The pair settings are shared in both directions.");
            Row();
            if(Btn("Coastal starter") && (W.surfaces.Count==0 || EditorUtility.DisplayDialog("Replace transition set?","Replaces the current materials and pair settings.","Replace","Cancel")))CoastalSet(D);
            using(new EditorGUI.DisabledScope(W.surfaces.Count>=8))
            {
                if(Btn("Add current fill"))AddSurface(W,new Bitmap(D.size,new Loom(D).Tile(46,0)){name=D.title});
                if(Btn("Add PNG"))Run(()=>{var b=ReadPng(false);if(b!=null)AddSurface(W,b);});
            }
            End();
            int count=W.surfaces.Count;
            if(count==0)return;
            var names=W.surfaces.Select((b,i)=>(i+1)+"  "+b.name).ToArray();
            terrainA = Explain("Material", terrainA, Choose("Material",Mathf.Clamp(terrainA,0,count-1),names));
            var selected=W.surfaces[terrainA];
            selected.name = Explain("Label", selected.name, EditorGUILayout.TextField("Label",selected.name));
            Row();if(Btn("Edit in Pixels"))DrawOn(selected.Copy());
            using(new EditorGUI.DisabledScope(!HasCanvas)){if(Btn("Use canvas"))W.surfaces[terrainA]=Scratch();}
            if(Btn("Remove"))
            {
                W.surfaces.RemoveAt(terrainA);
                W.joins.RemoveAll(r=>r.a==terrainA || r.b==terrainA);
                foreach(var r in W.joins){if(r.a>terrainA)r.a--;if(r.b>terrainA)r.b--;}
                End();return;
            }
            End();
            if(count<2){Note("Add a second tile to start a transition.");return;}
            terrainB = Explain("Neighbor", terrainB, Choose("Neighbor",Mathf.Clamp(terrainB,0,count-1),names));
            terrainC = Explain("Third tile", terrainC, Choose("Third tile",Mathf.Clamp(terrainC,0,count-1),names));
            var pair=W.joins.Find(r=>r.a==Math.Min(terrainA,terrainB)&&r.b==Math.Max(terrainA,terrainB));
            if(pair!=null)
            {
                pair.edge = Explain("Transition", pair.edge, (BorderJoin)EditorGUILayout.EnumPopup("Transition",pair.edge));
                pair.amount = Explain("Strength %", pair.amount, Slide("Strength %",pair.amount,0,100));pair.width = Explain("Depth", pair.width, Slide("Depth",pair.width,1,D.size/2));
                Row();if(Btn("Copy to all pairs"))foreach(var r in W.joins){r.edge=pair.edge;r.amount=pair.amount;r.width=pair.width;}
                if(Btn("Swap view"))(terrainA,terrainB)=(terrainB,terrainA);End();
            }
            else Note("Select two different materials to edit a pair.");
            if(Section("Diagonal edges and foam"))
            {
                W.diagonals = Explain("Use diagonals", W.diagonals, Toggle("Use diagonals",W.diagonals));
                W.foamSpeed = Explain("Foam FPS", W.foamSpeed, Slide("Foam FPS",W.foamSpeed,1,16));
                joinFrame = Explain("Foam frame", joinFrame, Slide("Foam frame",joinFrame,0,3));
                joinTurn = Explain("Quarter turns", joinTurn, Slide("Quarter turns",joinTurn,0,3));
            }
            string key=terrainA+"/"+terrainB+"/"+terrainC+"/"+joinTurn+"/"+joinFrame+"/"+D.size;
            if(!junctionPreview||junctionKey!=key||GUI.changed)
            {
                junctionKey=key;if(junctionPreview)DestroyImmediate(junctionPreview);
                int n=D.size;
                int[] map={terrainA,terrainA,terrainB,terrainA,terrainA,terrainB,terrainC,terrainC,terrainB};
                var image=new Bitmap(3*n,new int[9*n*n]);
                var surfaces=W.surfaces.ToArray();var pairs=W.joins.ToArray();
                for(int i=0;i<9;i++)
                {
                    int[] neighbors=new int[8];
                    for(int j=0;j<8;j++)
                    {
                        int x=i%3+Connections.Dx[j],y=i/3-Connections.Dy[j];
                        neighbors[j]=((j&1)==1&&!W.diagonals)||(uint)x>=3||(uint)y>=3?map[i]:map[x+y*3];
                    }
                    int[] piece=Workshop.Join(surfaces,pairs,map[i],neighbors,n,joinFrame);
                    for(int y=0;y<n;y++)Array.Copy(piece,y*n,image.pixels,((i/3*n+y)*3+i%3)*n,n);
                }
                for(int i=0;i<joinTurn;i++)PixelTools.Transform(image,false,false,true);
                junctionPreview=Texture(image.pixels,3*n);
            }
            var rect=GUILayoutUtility.GetRect(1,166,GUILayout.ExpandWidth(true));
            GUI.DrawTexture(rect,junctionPreview,ScaleMode.ScaleToFit);
            Row();if(Btn("Save example PNG"))Run(()=>{
                var path=EditorUtility.SaveFilePanel("Junction","","Junction","png");
                if(path.Length>0)File.WriteAllBytes(path,junctionPreview.EncodeToPNG());
            });
            if(Btn("Build transition palette"))Run(()=>{
                var parent=Parent();if(parent!=null)Selection.activeObject=AssetDatabase.LoadMainAssetAtPath(BuildTransitions(draft,parent));
            });End();
        }
        public static string BuildTransitions(StudioDesign design,string parent)
        {
            design.design.Accept();
            if(design.design.tools.surfaces.Count<2)throw new InvalidOperationException("Select two or more materials.");
            string dir=Folder(parent,design.design.title+" Transitions");
            var copy=Instantiate(design);copy.hideFlags=HideFlags.None;
            AssetDatabase.CreateAsset(copy,dir+"/Set.asset");
            var root=new GameObject("Transition palette",typeof(Grid));
            try
            {
                var child=new GameObject("Paint");child.transform.SetParent(root.transform,false);
                var map=child.AddComponent<Tilemap>();child.AddComponent<TilemapRenderer>();
                for(int k=0;k<copy.design.tools.surfaces.Count;k++)
                {
                    var tile=CreateInstance<JunctionTile>();tile.material=k;tile.source=copy;
                    tile.colliderType=Tile.ColliderType.None;
                    AssetDatabase.CreateAsset(tile,dir+"/"+(k+1)+" "+SafeName(copy.design.tools.surfaces[k].name)+".asset");
                    map.SetTile(new Vector3Int(k*2,0),tile);
                }
                var path=dir+"/Transition Palette.prefab";
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
                var palette=CreateInstance<GridPalette>();palette.name="Palette Settings";
                palette.cellSizing=GridPalette.CellSizing.Manual;
                AssetDatabase.AddObjectToAsset(palette,prefab);AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);return path;
            }
            finally{DestroyImmediate(root);}
        }
    }
}
