using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        [SerializeField] bool workshop;
        [SerializeField] int workPage,link;
        bool onion,showNext,filterVariants;
        int onionAlpha=35,patchSeed,rollFields=7;
        Texture2D onionTex;
        string onionKey;
        Workshop W => D.tools ??= new Workshop();
        static readonly string[] Pages={"Materials","Shape","Details","Color","Variations","Transitions","Animation","Environment","Pixels","Physics","Export","Library"};
        static readonly string[] Slots={"Top","Right","Bottom","Left","Outer NE","Outer SE","Outer SW","Outer NW","Inner NE","Inner SE","Inner SW","Inner NW"};
        void Jump(int index)
        {
            focusCanvas=false;
            if(!workshop)priorTab=tab;
            scrollToPage=true;
            hiddenGroups&=~(1<<Family(index));
            filterText="";targetSetting=null;reveal=false;highlightUntil=0;
            ResetExample(index);junctionKey=null;ClearMiniatures();workshop=true;workPage=index;tab=0;rightScroll=Vector2.zero;Invalidate();
        }
        void BackTo(int index){GoTab(index);}
        void WorkshopPanel()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(30);
            EditorGUILayout.BeginVertical();
            if(workPage==6)DeskButton("Timeline and GIF export",AnimationDesk);
            if(workPage==8)DeskButton("Inspect all tiles",Gallery);
            if(workPage==9)DeskButton("Inspect collisions on map",Sandbox);
            if(workPage==10){Row();DeskButton("Test rules",RuleDesk);DeskButton("Export preview",Publish);End();}
            switch(workPage)
            {
                case 0: MixPanel(); break;
                case 1: PlatformPanel();break;
                case 2: MaskPanel(); break;
                case 3: GradePanel();break;
                case 4: VariantPanel();break;
                case 5: JoinPanel();break;
                case 6: TimePanel();break;
                case 7: ClimatePanel();break;
                case 8: LinkPanel();break;
                case 9: BodyPanel();break;
                case 10: DeliveryPanel();break;
                case 11: CollectionPanel();break;
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }
        void MixPanel()
        {
            if(Section("Material blend"))
            {
                Note("Mix a second procedural material into Surface. Keep your imported artwork on the first layer.");
                W.second = Explain("Second", W.second, Choose("Second",W.second,Library.Materials));
                W.mix = Explain("Mix %", W.mix, Slide("Mix %",W.mix,0,100));
                if(D.parts[0].classic)Note("Material mixing also applies to a transferred Classic surface.");
                Row(); if(Btn("Edit layers"))BackTo(0);
                if(Btn("Pattern editor"))BackTo(5);End();
            }
            if(Section("Pixel finish"))
            {
                W.block = Explain("Block size", W.block, Slide("Block size",W.block,1,Math.Min(16,D.size)));
                W.levels = Explain("RGB steps", W.levels, Slide("RGB steps",W.levels,0,32));
                W.detail = Explain("Detail %", W.detail, Slide("Detail %",W.detail,0,100));
                W.outline = Explain("Outline", W.outline, Slide("Outline",W.outline,0,6));
                if(W.outline>0)W.ink = Explain("Outline ink", W.ink, InkField("Outline ink",W.ink));
                Note("0 or 1 RGB steps keeps the full palette. Outlines trace transparent edges.");
                W.repair = Explain("Repair seams", W.repair, Toggle("Repair seams",W.repair));
                Note("Repairs copy the first row and column to the opposite edge on fills. Locks take priority.");
                if(Btn("Check all fill seams"))Run(()=>{
                    var l=new Loom(D);int count=0;
                    for(int f=0;f<D.Frames;f++)for(int id=46;id<(D.HasBackground?64:56);id++)count+=Workshop.Seams(l.Tile(id,f),D.size,false);
                    ShowNotification(new GUIContent(count+" opposite-edge differences"));
                });
            }
        }
        int InkField(string label,int value){Row();GUILayout.Label(label,Width(106));int c=Pick(value);End();return c;}
        void GradePanel()
        {
            if(Section("Replace one ink"))
            {
                W.replace = Explain("Replace", W.replace, Toggle("Replace",W.replace));
                W.from = Explain("Find", W.from, InkField("Find",W.from));W.to = Explain("Replace with", W.to, InkField("Replace with",W.to));
                W.tolerance = Explain("Tolerance", W.tolerance, Slide("Tolerance",W.tolerance,0,100));
                Row();if(Btn("Use pixel pen"))W.from=color;
                if(Btn("Swap inks"))(W.from,W.to)=(W.to,W.from);
                if(Btn("Palette"))BackTo(1);End();
            }
            if(Section("Adjustment layers"))
            {
                if(W.adjustments.Count<32 && Btn("Add adjustment"))W.adjustments.Add(new Adjustment());
                for(int i=0;i<W.adjustments.Count;i++)
                {
                    var a=W.adjustments[i];
                    Row();a.visible = Explain("Grade", a.visible, Toggle("Grade "+(i+1),a.visible), i);
                    if(i>0 && Btn("Earlier")){W.adjustments.RemoveAt(i);W.adjustments.Insert(i-1,a);}
                    bool remove=Btn("Remove");End();
                    if(remove){W.adjustments.RemoveAt(i);break;}
                    if(!a.visible)continue;
                    a.hue = Explain("Hue", a.hue, Slide("Hue",a.hue,-180,180), i);a.saturation = Explain("Saturation", a.saturation, Slide("Saturation",a.saturation,-100,100), i);
                    a.light = Explain("Lightness", a.light, Slide("Lightness",a.light,-80,80), i);a.contrast = Explain("Contrast", a.contrast, Slide("Contrast",a.contrast,-100,100), i);a.warmth = Explain("Warmth", a.warmth, Slide("Warmth",a.warmth,-80,80), i);
                }
            }
        }
        bool HasCanvas=>canvas?.Valid==true;
        Bitmap Scratch(int id=-1)
        {
            var b=SingleTile.Resize(Composite(),D.size);b.cell=id;return b;
        }
        void DrawOn(Bitmap b)
        {
            Canvas(b);BackTo(3);advancedControls=false;
        }
        void MaskPanel()
        {
            if(Section("Layer stencil"))
            {
                active = Explain("Layer", active, Choose("Layer",active,LayerNames()));
                if(P.classic || P.type==PartType.Corners)Note("Choose a Studio artwork or paint layer. Classic layers and the corner silhouette are combined before masks.");
                else
                {
                    P.mask??=new Bitmap();
                    Note("Opaque paint reveals this layer. Empty pixels hide it. Use Pixels to draw a stencil.");
                    Row();if(Btn("Draw stencil"))DrawOn(P.mask.Valid?P.mask.Copy():PixelTools.Blank(D.size));
                    if(Btn("Load mask"))Run(()=>{var b=ReadPng(false);if(b!=null)P.mask=b;});
                    using(new EditorGUI.DisabledScope(!HasCanvas)){if(Btn("Apply canvas"))P.mask=Scratch();}
                    End();
                    if(P.mask.Valid)
                    {
                        Row();if(Btn("Invert mask"))Invert(P.mask);
                        if(Btn("Expand"))Grow(P.mask,true);
                        if(Btn("Shrink"))Grow(P.mask,false);
                        if(Btn("Remove"))P.mask=new Bitmap();End();
                    }
                    Title("Handmade texture brush");
                    if(Btn("Draw a new stamp")) DrawOn(PixelTools.Blank(D.size));
                    using(new EditorGUI.DisabledScope(!HasCanvas))
                    {
                        if(Btn("Repeat canvas as a texture"))
                        {
                            var p=Library.New(PartType.Texture,7);p.art=Scratch();p.smooth=0;D.parts.Add(p);active=D.parts.Count-1;
                        }
                    }
                }
            }
            if(Section("Large details"))
            {
                var v=W.variants;
                Note("Stamp across grid cells on the Sample prefab or a Tilemap with World Effects. Transparent pixels show the tiles underneath.");
                Row();using(new EditorGUI.DisabledScope(!HasCanvas)){if(Btn("Use canvas"))v.stamp=canvas.Copy();}
                if(Btn("Clear stamp"))v.stamp=new Bitmap();End();
                v.span = Explain("Width in tiles", v.span, Slide("Width in tiles",v.span,1,6));
                v.spacing = Explain("Gap", v.spacing, Slide("Gap",v.spacing,0,16));v.chance = Explain("Chance %", v.chance, Slide("Chance %",v.chance,0,100));
            }
        }
        static void Invert(Bitmap b){for(int i=0;i<b.pixels.Length;i++)b.pixels[i]=b.pixels[i]<0?0xffffff:-1;}
        static void Grow(Bitmap b,bool grow)
        {
            var original=b.Copy();int n=b.size;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            for(int d=0;d<8;d+=2)
            {
                int u=x+Connections.Dx[d],v=y+Connections.Dy[d];
                if(((uint)u<n && (uint)v<n && original.pixels[u+v*n]>=0)==grow)b.pixels[x+y*n]=grow?0xffffff:-1;
            }
        }
        void LinkPanel()
        {
            if(Section("Build from a drawing"))
            {
                Note("Draw a full tile, then choose Use as center and keep links. Draw an edge on a blank canvas and choose Linked artwork → Link canvas.");
                Row();if(Btn("Draw center"))DrawOn(PixelTools.Blank(D.size)); if(Btn("Edit canvas"))BackTo(3);End();
                link = Explain("Feature", link, Choose("Feature",link,Slots));
                var b=W.links.Find(t=>t.cell==link);
                Row();if(Btn("Draw "+Slots[link]))DrawOn(b?.Copy()??PixelTools.Blank(D.size));
                using(new EditorGUI.DisabledScope(!HasCanvas))
                    if(Btn("Link canvas")){W.links.RemoveAll(t=>t.cell==link);W.links.Add(Scratch(link));}
                End();
                Note(Enumerable.Range(0,46).Count(i=>Workshop.Matches(link,Connections.Mask(i)))+" shapes match. "+W.links.Count+" links saved.");
                if(b!=null)
                {
                    Row();if(Btn("Rotate"))PixelTools.Transform(b,false,false,true);
                    if(Btn("Mirror X"))PixelTools.Transform(b,true,false,false);
                    if(Btn("Mirror Y"))PixelTools.Transform(b,false,true,false);End();
                    if(Btn("Rotate copies to all four directions"))
                    {
                        var t=b.Copy();
                        for(int i=1;i<4;i++)
                        {
                            PixelTools.Transform(t,false,false,true);int id=link/4*4+(link+i)%4;
                            W.links.RemoveAll(e=>e.cell==id);t.cell=id;W.links.Add(t.Copy());
                        }
                    }
                    Row();if(Btn("Cut painted pixels"))for(int i=0;i<b.pixels.Length;i++)if(b.pixels[i]>=0)b.pixels[i]=-2;
                    if(Btn("Unlink"))W.links.Remove(b);End();
                }
            }
            if(Section("Protect pixels"))
            {
                cell = Explain("Shape", cell, Slide("Shape",cell,0,63));
                Note(PieceName(cell)+" • Canvas ink stays fixed even after a shuffle. Empty pixels stay editable.");
                Row();using(new EditorGUI.DisabledScope(!HasCanvas))
                {
                    if(Btn("Lock ink here")){W.locks.RemoveAll(x=>x.cell==cell);W.locks.Add(Scratch(cell));}
                    if(Btn("Lock on all")){W.locks.RemoveAll(x=>x.cell==-1);W.locks.Add(Scratch());}
                }End();
                Row();if(Btn("Unlock here"))W.locks.RemoveAll(x=>x.cell==cell);
                if(Btn("Clear global lock"))W.locks.RemoveAll(x=>x.cell==-1);End();
            }
            if(Section("Import a sprite sheet",false))
            {
                SheetImportPanel();
            }
        }
        void VariantPanel()
        {
            var v=W.variants;
            if(Section("Interior distribution"))
            {
                v.weighted = Explain("Use weights", v.weighted, Toggle("Use weights",v.weighted));
                v.separate = Explain("Avoid repeats", v.separate, Toggle("Avoid repeats",v.separate));
                v.patch = Explain("Patch size", v.patch, Slide("Patch size",v.patch,1,12));
                v.offset = Explain("Pattern seed", v.offset, EditorGUILayout.IntField("Pattern seed",v.offset));
                v.diagonal = Explain("Diagonal bands", v.diagonal, Toggle("Diagonal bands",v.diagonal));
                if(Btn("Paint a full test patch")) draft.map.Reset(3);
                Note("Weights affect the connected brush. Choose five or more nonzero weights to guarantee different cardinal neighbors. An all-zero set uses Fill 1.");
            }
            if(Section("Fill weights"))
            {
                Row();if(Btn("Equal"))v.weights=Enumerable.Repeat(10,10).ToArray();
                if(Btn("Rare details"))v.weights=new[]{55,20,12,8,4,1,0,0,0,0};
                if(Btn("Reverse"))Array.Reverse(v.weights);End();
                Row();if(Btn("Shuffle slots"))v.weights=v.weights.OrderBy(_=>Guid.NewGuid()).ToArray();
                if(Btn("Normalize")){int sum=v.weights.Sum();if(sum>0)for(int i=0;i<10;i++)v.weights[i]=Mathf.RoundToInt(100f*v.weights[i]/sum);}
                End();
                filterVariants = Explain("Hide unused", filterVariants, Toggle("Hide unused",filterVariants));
                if(GUI.changed && v.weights.Any(t=>t<0))v.weights=Array.ConvertAll(v.weights,t=>Math.Max(0,t));
                int total=v.weights.Sum();
                for(int i=0;i<10;i++)
                {
                    if(filterVariants&&v.weights[i]==0)continue;
                    Row();v.weights[i] = Explain("Fill", v.weights[i], Slide("Fill "+(i+1)+"   "+(total==0?0:100*v.weights[i]/total)+"%",v.weights[i],0,100), i);
                    if(Btn("Edit",Width(48))){cell=46+i;LoadTile();BackTo(3);}End();
                }
                if(!v.weighted)Note("Enable Use weights to apply these odds and neighbor rules to the connected brush.");
                if(Btn("Measure 64 × 64 grid"))
                {
                    var hits=new int[10];int same=0;
                    for(int y=0;y<64;y++)for(int x=0;x<64;x++)
                    {
                        int k=v.Fill(x,y,D.seed);hits[k-46]++;
                        if(k==v.Fill(x+1,y,D.seed))same++;
                        if(k==v.Fill(x,y+1,D.seed))same++;
                    }
                    EditorUtility.DisplayDialog("Connected fill sample","Fill counts   "+string.Join(" / ",hits)+"\nAdjacent repeats   "+(100f*same/8192).ToString("0.0")+"%","OK");
                }
            }
            if(Section("Color variation"))
            {
                v.hue = Explain("Hue ±", v.hue, Slide("Hue ±",v.hue,0,45));v.saturation = Explain("Saturation ±", v.saturation, Slide("Saturation ±",v.saturation,0,35));v.brightness = Explain("Light ±", v.brightness, Slide("Light ±",v.brightness,0,35));
            }
        }
    }
}
