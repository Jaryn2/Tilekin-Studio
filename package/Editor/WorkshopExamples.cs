using System;
using System.Linq;
using UnityEngine;
using static Tilekin.Connections;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        sealed class Comparison
        {
            public int[] left,right;
            public string a,b;
            public int Side=>(int)Math.Sqrt(right.Length);
            public Func<double,int[]> motion,reference;
            public Comparison(int[] first,int[] last,string from="Without",string to="Current")
            {left=first;right=last;a=from;b=to;}
            public Comparison(int[] first,Func<double,int[]> animate,string from,string to)
                :this(first,animate(.56),from,to){motion=animate;}
        }
        const int Lemon=0xffca67,Teal=0x61efd0,Pink=0xff5375,Deep=0x19232c;
        static int[] GridImage(int n,Func<int,int,int> pixel)
        {
            var image=new int[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)image[y*n+x]=pixel(x,y);
            return image;
        }
        static int[] Fit(int[] source,int n)
        {
            int size=(int)Math.Sqrt(source.Length);
            return size==n?source:GridImage(n,(x,y)=>source[x*size/n+y*size/n*size]);
        }

        // The small row icons use stable teaching samples. For the larger card,
        // start with the actual draft. If the selected setting has no visible
        // effect, explicitly label the example instead of implying a change.
        Comparison Illustrate(int page,string key,int index,bool icon)
        {
            var d=icon?Library.Preset(page==1||page==9?2:0):D;
            if(icon)d.size=16;
            if(page==5&&Array.IndexOf("Shape and light|Grass cover|Snow caps|Erosion|Cliff depth|Sun strength|Sun angle|Blend with|Blend amount|End slopes".Split('|'),key)>=0)
            {
                var bp=key=="End slopes"?Library.Preset(2):Library.Preset(0);
                var before=new Loom(bp).Tile(Connections.Index(4,0,0,0),0);
                var r=bp.relief;r.enabled=true;
                switch(key)
                {
                    case "Grass cover":r.turf=86;break;
                    case "Snow caps":r.snow=93;break;
                    case "Erosion":r.weathering=85;break;
                    case "Cliff depth":r.depth=8;break;
                    case "Blend with":case "Blend amount":r.biome=2;r.blend=97;break;
                    case "End slopes":r.ramps=true;break;
                    default:r.light=97;r.azimuth=key=="Sun angle"?70:230;break;
                }
                return new Comparison(before,new Loom(bp).Tile(Connections.Index(4,0,0,0),0),"Before","Example");
            }
            if(page==10&&(key=="Rule Tile"||key=="Connections"||key=="Interior fills"||
                key=="Rule animation"||key=="Test neighbors"||key=="Custom rules"))
            {
                int mask=key=="Connections"?253:key=="Interior fills"?255:icon?124:studioRules.test;
                var render=new Loom(d);
                var result=d.rules.Resolve(mask,out _);
                if(key=="Connections")
                    return new Comparison(render.Tile(46,0),render.Tile(Connections.Index(253,0,0,0),0),"4 sides","8 nearby");
                if(key=="Rule animation")
                {
                    var ticks=d.Timeline();
                    var images=ticks.Distinct().ToDictionary(i=>i,i=>render.Tile(result,i));
                    var frames=ticks.Select(i=>images[i]).ToArray();
                    return new Comparison(frames[0],t=>frames[(int)(t*d.fps)%frames.Length],"Still","Loop");
                }
                var grid=GridImage(18,(x,y)=>{
                    int col=x/6-1,row=1-y/6;
                    if(x%6==5||y%6==5)return Deep;
                    if(col==0&&row==0)return Lemon;
                    int j=0;while(Connections.Dx[j]!=col||Connections.Dy[j]!=row)j++;
                    return (mask&(1<<j))==0?0x35404a:Teal;
                });
                return new Comparison(grid,render.Tile(result,0),"Neighbors","Piece");
            }
            if(key=="Add adjustment")return Illustrate(3,"Hue",0,true);
            if(key=="Coastal starter")return Illustrate(5,"Transition",0,true);
            if(key=="Invert mask"||key=="Shrink"||key=="Expand"||key=="Draw stencil"||key=="Apply canvas"||
                key=="Draw motion mask"||key=="Invert motion mask"||page==8&&key!="Shape"&&key!="Feature")
                return DrawingExample(d,page,key,icon);
            Comparison pair;
            switch(page)
            {
                case 0:case 1:case 3:pair=FinishExample(d,page,key,index,icon);break;
                case 2:pair=StencilExample(d,key,icon);break;
                case 4:pair=FillExample(d,key,index,icon);break;
                case 5:pair=BoundaryExample(d,key,icon);break;
                case 6:pair=TimingExample(d,key,icon);break;
                case 7:pair=WeatherExample(d,key,icon);break;
                case 8:pair=LinkExample(d,key,icon);break;
                case 9:pair=PhysicsExample(d,key,icon);break;
                case 10:pair=ExportExample(d,key,icon);break;
                default:pair=LibraryExample(d,key,icon);break;
            }
            if(!icon&&pair.motion==null&&pair.left.SequenceEqual(pair.right))
            {
                var other=Illustrate(page,key,index,true);
                other.a="Example";
                other.b=key=="Block size"?"4 px":key=="RGB steps"?"3 steps":key=="Outline"?"2 px":
                    key=="Mix %"?"78%":key=="Rise %"?"65%":key=="Patch size"?"3 tiles":
                    key=="Hue"?"+110°":key=="Saturation"?"−100":"Result";
                return other;
            }
            return pair;
        }
        Comparison FinishExample(Blueprint original,int page,string key,int index,bool demo)
        {
            var d=demo?original:CopyOf(original);
            var t=d.tools;int n=d.size,id=page==1||key.StartsWith("Outline")?0:46;
            int[] Render()=>new Loom(d,season,light).Tile(id,0);
            bool example=demo;
            if(page==1)
            {
                if(d.view!=View.Platformer)return Illustrate(1,key,index,true);
                var p=t.platform;
                example|=!p.enabled;
                p.enabled=true;
                if(demo)
                {
                    p.thickness=key=="Shape ledges"?8:11;
                    p.roots=key=="Roots"?6:0;p.vines=key=="Vines"?6:0;
                    p.underside=key=="Under shade"?3:0;p.overhang=key=="Overhang"?5:0;
                    p.ends=key=="Ends"?LedgeEnd.Round:LedgeEnd.Square;
                    p.wallWidth=key=="Side width"||key.EndsWith("face")?4:0;
                    p.left=0xffc269;p.right=0x793760;
                    p.floating=key=="Island taper";p.slope=key=="Rise %"?65:0;
                    p.cracks=key=="Crack depth %"?95:0;
                    p.ladder=key=="Ladder"||key=="Rung gap"||key=="Rail";
                }
                int look=Array.IndexOf(Looks5,key);
                if(look>=0)
                {
                    var before=Render();ApplyProfile(p,n,look);
                    return new Comparison(before,Render(),"Current","Preset");
                }
                if(key=="Breakable"||key=="Hits to break")
                {
                    var tile=Fit(Render(),20);int hits=t.weather.damageStages;
                    return new Comparison(tile,seconds=>{
                        int k=(int)(seconds*2)%(hits+1);
                        return GridImage(20,(x,y)=>y>=18&&x%2==0&&x/2<hits?(x/2<k?Pink:Lemon):
                            k==hits?-1:k>0&&x==9+y%3&&y<20*k/hits?Deep:tile[y*20+x]);
                    },"Intact","Hit demo");
                }
                if(key=="One-way")
                {
                    var tile=Fit(Render(),24);
                    return new Comparison(tile,GridImage(24,(x,y)=>x>=10&&x<=13&&y>6||Math.Abs(x-11)<=y-2&&y>=2&&y<=8?Teal:tile[y*24+x]),"Ledge","Jump up");
                }
            }
            if(page==0&&demo)
            {
                t.second=42;t.mix=key=="Second"||key=="Mix %"?78:0;t.levels=key=="RGB steps"?3:0;
                t.block=key=="Block size"?4:1;
                if(key=="Detail %")t.detail=0;
                if(key.StartsWith("Outline")){d.Find(PartType.Base).visible=false;t.outline=2;t.ink=0xffb047;}
                t.repair=key=="Repair seams";
                if(t.repair)d.seamless=false;
            }
            if(page==3&&demo)
            {
                int ink=Render().Where(c=>c>=0).GroupBy(c=>c).OrderByDescending(g=>g.Count()).First().Key;
                t.from=ink;t.to=0xff925b;t.tolerance=35;
                t.replace=key=="Find"||key=="Replace"||key=="Replace with"||key=="Tolerance";
                t.adjustments.Add(new Adjustment{hue=key=="Hue"||key=="Grade"?110:0,
                    saturation=key=="Saturation"?-100:0,contrast=key=="Contrast"?90:0,
                    warmth=key=="Warmth"?64:0,light=key=="Lightness"?45:0});index=0;
            }
            if(key=="Second"&&t.mix==0){t.mix=70;example=true;}
            if(page==3&&key!="Replace"&&!t.replace&&(key=="Find"||key=="Replace with"||key=="Tolerance"))
            {t.replace=true;example=true;}
            var after=Render();var shape=t.platform;
            var grade=index<t.adjustments.Count?t.adjustments[index]:new Adjustment();
            switch(key)
            {
                case "Second":case "Mix %":t.mix=0;break;
                case "Block size":t.block=1;break;
                case "RGB steps":t.levels=0;break;
                case "Detail %":t.detail=t.detail==100?0:100;break;
                case "Outline":case "Outline ink":t.outline=0;break;
                case "Repair seams":t.repair=false;break;
                case "Shape ledges":shape.enabled=false;break;
                case "Thickness":shape.thickness=0;break;
                case "Ends":shape.ends=LedgeEnd.Square;break;
                case "Overhang":shape.overhang=0;break;
                case "Roots":shape.roots=0;break;
                case "Vines":shape.vines=0;break;
                case "Under shade":shape.underside=0;break;
                case "Side width":shape.wallWidth=0;break;
                case "Left face":shape.left=shape.right;break;
                case "Right face":shape.right=shape.left;break;
                case "Island taper":shape.floating=false;break;
                case "Rise %":shape.slope=0;break;
                case "Ladder":shape.ladder=false;break;
                case "Rail":shape.rail=0x353b51;break;
                case "Rung gap":shape.rungGap=shape.rungGap<=4?8:2;break;
                case "Crack depth %":shape.cracks=0;break;
                case "Tolerance":t.tolerance=0;break;
                case "Replace":case "Find":case "Replace with":t.replace=false;break;
                case "Grade":grade.visible=false;break;
                case "Hue":grade.hue=0;break;
                case "Saturation":grade.saturation=0;break;
                case "Lightness":grade.light=0;break;
                case "Warmth":grade.warmth=0;break;
                case "Contrast":grade.contrast=0;break;
            }
            string start="Reference",end="Current";
            switch(key)
            {
                case "Second":case "Mix %":start="0%";end=original.tools.mix+"%";break;
                case "RGB steps":start="Full";end=original.tools.levels+" steps";break;
                case "Block size":start="1 px";end=original.tools.block+" px";break;
                case "Outline":start="Off";end=original.tools.outline+" px";break;
                case "Rise %":start="Flat";end=original.tools.platform.slope+"%";break;
                case "Detail %":start=t.detail+"%";end=original.tools.detail+"%";break;
                case "Thickness":start="Full";end=original.tools.platform.thickness+" px";break;
            }
            return new Comparison(Render(),after,start,example?"Example":end);
        }
        Comparison DrawingExample(Blueprint d,int page,string key,bool demo)
        {
            Bitmap source=null;
            if(!demo)
            {
                if(key=="Apply canvas"||key=="Link canvas"||key.StartsWith("Lock"))source=canvas;
                else if(page==8)source=d.tools.links.Find(b=>b.cell==link);
                else source=page==6?d.tools.motionMask:P.mask;
            }
            bool sample=source?.Valid!=true;
            var bitmap=sample?new Bitmap(16,GridImage(16,(x,y)=>x>=3&&x<=7&&y>=3&&y<=12||y>=9&&y<=12&&x>=3&&x<=12?Lemon:-1)):source.Copy();
            int[] Ink()=>bitmap.pixels.Select(c=>c==-2?Pink:c).ToArray();
            var before=Ink();
            switch(key)
            {
                case "Expand":Grow(bitmap,true);break;
                case "Shrink":Grow(bitmap,false);break;
                case "Invert mask":case "Invert motion mask":Invert(bitmap);break;
                case "Mirror X":case "Mirror Y":case "Rotate":
                    PixelTools.Transform(bitmap,key=="Mirror X",key=="Mirror Y",key=="Rotate");break;
                default:
                    var tile=Fit(new Loom(d).Tile(page==8?cell:46,0),bitmap.size);
                    return new Comparison(before,tile.Select((c,i)=>page==8?
                        (before[i]<0?c:key=="Cut painted pixels"?-1:before[i]):before[i]<0?-1:c).ToArray(),sample?"Example":"Ink","Result");
            }
            return new Comparison(before,Ink(),sample?"Example":"Original","Result");
        }
        Comparison StencilExample(Blueprint d,string key,bool demo)
        {
            var v=d.tools.variants;
            if(key=="Layer")
            {
                int k=demo?1:Mathf.Clamp(active,0,d.parts.Count-1);
                var layer=d.parts[k];var tile=new Loom(d).Tile(0,0);
                if(!demo&&layer.mask?.Valid==true&&!layer.classic&&layer.type!=PartType.Corners)
                {
                    var other=CopyOf(d);other.parts[k].mask=new Bitmap();
                    return new Comparison(new Loom(other).Tile(0,0),tile);
                }
                int n=d.size;
                return new Comparison(tile,GridImage(n,(x,y)=>x+y<n?tile[y*n+x]:-1),"Example","Stencil");
            }
            var floor=Fit(new Loom(d).Tile(46,0),4);
            int Base(int x,int y)=>floor[(y%4)*4+x%4];
            bool art=v.stamp.Valid;
            int step=(v.spacing+v.span)*4,extent=v.span*4;
            var stamps=GridImage(48,(x,y)=>{
                int u=x%step,w=y%step;
                if(u<extent&&w<extent&&v.Anchor((x-u)/4,(y-w)/4,d.seed))
                {
                    int c=art?v.stamp.Sample(u,w,extent):Math.Abs(u-extent/2)+Math.Abs(w-extent/2)<extent*.48?Lemon:-1;
                    if(c>=0)return c;
                }
                return Base(x,y);
            });
            return new Comparison(GridImage(48,Base),stamps,"Ground",art?"Stamps":"Example");
        }
        static readonly int[] FillColors={0x117267,0x507880,0x82c899,0x456369,0x946688,0x786944,0x4c7287,0x98946c,0x67a19a,0x555075};
        static Comparison FillExample(Blueprint d,string key,int index,bool demo)
        {
            var v=d.tools.variants;
            if(demo){v.patch=key=="Patch size"||key=="Diagonal bands"?3:1;v.diagonal=true;v.separate=key=="Avoid repeats";v.hue=40;v.saturation=35;v.brightness=35;}
            if(key.EndsWith("±"))
            {
                int[] tile=Fit(new Loom(d).Tile(46,0),8);
                int Original(int x,int y)=>tile[x%8+y%8*8];
                var tint=new Distribution{patch=v.patch,hue=key=="Hue ±"?v.hue:0,saturation=key=="Saturation ±"?v.saturation:0,brightness=key=="Light ±"?v.brightness:0};
                return new Comparison(GridImage(32,Original),GridImage(32,(x,y)=>tint.Tint(Original(x,y),x/8,y/8,d.seed)));
            }
            var plain=new Distribution{patch=v.patch,offset=v.offset,diagonal=v.diagonal,separate=v.separate,weights=v.weights};
            switch(key)
            {
                case "Patch size":plain.patch=1;break;
                case "Avoid repeats":plain.separate=false;break;
                case "Diagonal bands":plain.diagonal=false;break;
                case "Pattern seed":plain.offset=0;break;
                default:plain=new Distribution();break;
            }
            if(demo&&key=="Use weights")v.weights=new[]{70,10,10,10,0,0,0,0,0,0};
            if(demo&&key=="Pattern seed")v.offset=125;
            int[] Diagram(Distribution settings)=>GridImage(12,(x,y)=>{
                int k=settings.Fill(x,y,d.seed)-46;
                return k==index?Lemon:FillColors[k];
            });
            if(key=="Rare details"||key=="Equal"||key=="Reverse")
            {
                var change=new Distribution{weights=key=="Equal"?plain.weights:key=="Rare details"?
                    new[]{55,20,12,8,4,1,0,0,0,0}:v.weights.Reverse().ToArray()};
                return new Comparison(Diagram(v),Diagram(change),"Weights","Preset");
            }
            if(key=="Fill")return new Comparison(new Loom(d).Tile(46+index,0),Diagram(v),"Fill "+(index+1),v.weighted?"Sample":"If enabled");
            if(key=="Hide unused")return ListExample(10,i=>i<5,false);
            return new Comparison(Diagram(plain),Diagram(v),"Reference",v.weighted?"Sample":"If enabled");
        }
        Comparison LinkExample(Blueprint d,string key,bool demo)
        {
            int slot=demo?0:link;
            if(key=="Shape")
            {
                int k=demo?0:cell;
                var tile=new Loom(d).Tile(k,0);
                return new Comparison(tile,GridImage(d.size,(x,y)=>{
                    int c=!demo&&HasCanvas?canvas.Sample(x,y,d.size):x==d.size/2||y==d.size/2?Lemon:-1;
                    return c<0?tile[x+y*d.size]:c;
                }),"Piece",!demo&&HasCanvas?"With ink":"Example");
            }
            int bit=1<<(slot%4*2);
            int mask=slot<4?255^bit:slot<8?255^bit^(1<<((slot*2+2)%8)):255^(bit*2);
            int id=Index(mask,0,0,0);
            var src=Fit(new Loom(d).Tile(id,0),24);
            return new Comparison(src,GridImage(24,(x,y)=>{
                int i=y*24+x;for(int j=0;j<slot%4;j++)(x,y)=(y,23-x);
                bool mark=slot<4?y<3:slot<8?y<6&&x>=18:x>=18&&y<6&&(x==18||y==5);
                return mark?Lemon:src[i];
            }),"Piece","Position");
        }
    }
}
