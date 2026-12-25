using System;
using System.Linq;
using UnityEngine;
using static Tilekin.Connections;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        Comparison BoundaryExample(Blueprint d,string key,bool demo)
        {
            var w=d.tools;
            bool foam=key.StartsWith("Foam");
            if(demo)CoastalSet(d);
            int count=w.surfaces.Count;
            int a=demo?0:terrainA,b=demo?(foam?4:2):terrainB,c=demo?1:terrainC;
            if(count<2||a>=count||b>=count||a==b)return Illustrate(5,key,0,true);
            if(c>=count)c=a;
            var rule=w.joins.Find(r=>r.a==Math.Min(a,b)&&r.b==Math.Max(a,b));
            if(!demo&&foam&&rule?.edge!=BorderJoin.Foam)
            {
                var coast=Library.Preset(0);coast.tools.foamSpeed=w.foamSpeed;
                return BoundaryExample(coast,key,true);
            }
            var surfaces=w.surfaces.ToArray();var rules=w.joins.ToArray();
            int n=d.size;
            int[] map={a,a,b,a,a,b,c,c,b};
            if(key=="Use diagonals")map=new[]{a,a,b,a,a,a,b,a,a};
            int[] Render(int f,bool blend)
            {
                var image=new Bitmap(n*3,new int[9*n*n]);
                for(int i=0;i<9;i++)
                {
                    var around=new int[8];
                    for(int k=0;k<8;k++)
                    {
                        int x=i%3+Dx[k],y=i/3-Dy[k];
                        around[k]=!blend||(uint)x>=3||(uint)y>=3||((k&1)==1&&!w.diagonals)?map[i]:map[x+y*3];
                    }
                    var tile=Workshop.Join(surfaces,rules,map[i],around,n,f);
                    for(int y=0;y<n;y++)Array.Copy(tile,y*n,image.pixels,((i/3*n+y)*3+i%3)*n,n);
                }
                for(int k=0;k<(demo?0:joinTurn);k++)PixelTools.Transform(image,false,false,true);
                return image.pixels;
            }
            if(foam&&key=="Foam FPS")
            {
                var frames=Enumerable.Range(0,4).Select(f=>Render(f,true)).ToArray();
                return new Comparison(Render(0,false),t=>frames[(int)(t*w.foamSpeed)%4],"Hard",demo?"Example":"Foam");
            }
            return new Comparison(Render(0,false),Render(joinFrame,true),"Hard",demo?"Example":"Junction");
        }
        Comparison TimingExample(Blueprint d,string key,bool demo)
        {
            var source=d.tools;
            var w=new Workshop();
            var layer=d.parts[demo?1:Mathf.Clamp(active,0,d.parts.Count-1)];
            bool teaching=demo||d.Frames==1;
            int count=teaching?8:d.Frames;
            int speed=5,variation=0,loops=1,shiftX=0,shiftY=0;
            bool sync=true,travel=key.StartsWith("Travel");
            int Value(int actual,int neutral,int sample)
            {
                if(!demo&&actual!=neutral)return actual;
                teaching=true;return sample;
            }
            switch(key)
            {
                case "Animate":case "Layer":break;
                case "Frames":count=demo?12:count;break;
                case "Speed":speed=Value(d.fps,5,10);break;
                case "Speed variation ±%":variation=Value(d.speedVariation,0,20);break;
                case "Random starts":sync=false;teaching|=d.syncStart;break;
                case "Reverse":w.reverse=true;teaching|=!source.reverse;break;
                case "Start offset":w.phase=Value(source.phase,0,2);break;
                case "Rest ticks":w.rest=Value(source.rest,0,6);break;
                case "Extra rest ≤":w.delay=Value(source.delay,0,7);break;
                case "Repeat %":w.playChance=Value(source.playChance,100,50);break;
                case "Active %":w.chance=Value(source.chance,100,45);break;
                case "Playback":w.trigger=TriggerMode.Contact;teaching|=source.trigger!=w.trigger;break;
                case "Loops":loops=Value(layer.cycles,1,2);break;
                case "Travel X":shiftX=Value(layer.travelX,0,d.size/2);break;
                case "Travel Y":shiftY=Value(layer.travelY,0,d.size/2);break;
                default:
                    w.continuous=true;w.flowX=key=="Ticks up"?0:Value(source.flowX,0,1);
                    w.flowY=key=="Ticks right"?0:Value(source.flowY,0,1);
                    teaching|=!(source.gust||source.continuous);break;
            }
            if(key=="Frames"&&count==4){teaching=true;count=8;}
            var order=Enumerable.Range(0,count);
            if(w.reverse)order=order.Reverse();
            var ticks=order.Concat(Enumerable.Repeat(0,w.rest)).ToArray();
            // Dots keep speed and phase visible even if a tile's artwork is static.
            int[] Draw(double time,bool effect)
            {
                var data=new int[36*36];
                for(int i=0;i<9;i++)
                {
                    int x=i%3,y=2-i/3;
                    int length=effect?ticks.Length+w.Pause(x,y,d.seed,ticks.Length):key=="Frames"?4:count;
                    int start=effect?w.Start(x,y,0,d.seed,length,sync):0;
                    float fps=effect?MotionCells.Rate(speed,variation,x,y,0,d.seed):5;
                    bool run=effect?Hash(x,y,d.seed^411)%100<w.chance:!travel&&key!="Animate"&&key!="Layer";
                    if(effect&&w.trigger==TriggerMode.Contact&&time%3<1)run=false;
                    int t=run?((int)(time*fps)+start)%length:0;
                    float phase=effect?ticks[t<ticks.Length?t:0]*loops/(float)count:(float)t/length;
                    float angle=phase*2*Mathf.PI;
                    int u=travel?5+Mathf.RoundToInt(shiftX*phase*10/d.size):5+Mathf.RoundToInt(Mathf.Sin(angle)*3);
                    int v=travel?5+Mathf.RoundToInt(shiftY*phase*10/d.size):5-Mathf.RoundToInt(Mathf.Cos(angle)*3);
                    u=(u+20)%10;v=(v+20)%10;
                    for(int j=0;j<144;j++)
                    {
                        int px=j%12,py=j/12;
                        int r=(px-5)*(px-5)+(py-5)*(py-5);
                        data[(i/3*12+py)*36+x*12+px]=Math.Abs(px-u)<=1&&Math.Abs(py-v)<=1?(i==4?Lemon:Teal):
                            !travel&&r>=6&&r<=13?0x476677:Deep;
                    }
                }
                return data;
            }
            return new Comparison(Draw(0,false),t=>Draw(t,true),key=="Frames"?"4 frames":"Reference",teaching?"Example":"Timing")
                {reference=t=>Draw(t,false)};
        }
        static Comparison WeatherExample(Blueprint d,string key,bool demo)
        {
            var w=d.tools.weather;
            int[] tile=Fit(new Loom(d).Tile(46,0),16);
            if(key=="Blend seconds")
            {
                var winter=Fit(new Loom(d,Season.Winter).Tile(46,0),16);
                return new Comparison(tile,t=>{
                    float ratio=w.seasonSeconds>0?Mathf.Min(1,(float)(t%(w.seasonSeconds+1))/w.seasonSeconds):1;
                    return GridImage(16,(x,y)=>Palette.Mix(tile[y*16+x],winter[y*16+x],ratio));
                },"Summer","Winter");
            }
            int kind=1,rgb=0xace0ff,percent=100;float alpha=.85f;
            bool drift=false,example=demo||!w.enabled;
            int Amount(int value){if(value>0)return value;example=true;return 75;}
            switch(key)
            {
                case "Wetness":kind=0;rgb=0x122e54;alpha=Amount(w.wet)*.005f;break;
                case "Rain":percent=Amount(w.rain);break;
                case "Snow":case "Snow % / s":kind=2;rgb=0xedf7ff;alpha=Amount(w.snow)*.01f;break;
                case "Ice":kind=3;rgb=0x8ce8ff;alpha=.62f;break;
                case "Wind":case "Wind speed":drift=true;goto case "New grass";
                case "New grass":kind=4;rgb=0x7fe73b;percent=drift?100:Amount(w.growth);break;
                case "Spread":case "Moss":kind=5;percent=Amount(w.moss);rgb=0x7db126;break;
                case "Corruption":kind=5;percent=Amount(w.corruption);rgb=0x681497;break;
                case "Footprints":kind=6;rgb=0x281d12;break;
                case "Ripples":kind=7;rgb=0xdcfaff;break;
                case "Bend grass":kind=4;drift=true;rgb=0x8ce739;break;
                case "Glow ink":case "Glints":kind=19;rgb=w.glowInk;alpha=Amount(w.glow)*.01f;break;
                case "Effect":case "Coverage %":case "Color":
                    kind=w.ambient==Atmosphere.None?9:7+(int)w.ambient;
                    rgb=w.ambientColor;example|=w.ambient==Atmosphere.None;
                    percent=key=="Coverage %"?Amount(w.density):100;break;
            }
            if(demo)
            {
                // Crop into a single cell so fine particles are legible at 16 px.
                var one=(int[])tile.Clone();
                for(int y=0;y<16;y++)for(int x=0;x<16;x++)
                    if(WorldEffects.Mark(kind,x,15-y,3))one[y*16+x]=rgb;
                return new Comparison(tile,one,"Example","Effect");
            }
            int[] floor=GridImage(48,(x,y)=>tile[x%16+y%16*16]);
            int[] Draw(double t)
            {
                var data=(int[])floor.Clone();
                for(int i=0;i<9;i++)
                {
                    int h=Hash(i%3,i/3,d.seed);
                    if(key=="Spread"?Math.Abs(i%3-1)+Math.Abs(i/3-1)>t%3:h%100>=percent&&i!=4)continue;
                    int f=(int)(t*7+h%8)%8;
                    int shift=drift?Mathf.RoundToInt(Mathf.Sin((float)t*w.windSpeed+i)*Math.Max(1,w.wind*.05f)):0;
                    float a=key=="Snow % / s"?(float)(t*Math.Max(.5f,w.buildup)*.14%1):
                        kind==19?alpha*(.7f+.3f*Mathf.Sin((float)t*3)):alpha;
                    for(int y=0;y<16;y++)for(int x=0;x<16;x++)
                    {
                        if(!WorldEffects.Mark(kind,x,15-y,kind==5?h%4:f))continue;
                        int k=(i/3*16+y)*48+i%3*16+(x+16+shift)%16;
                        data[k]=Palette.Mix(data[k]<0?Deep:data[k],rgb,a);
                    }
                }
                return data;
            }
            return new Comparison(floor,Draw,"Ground",example?"Example":"Effect");
        }
    }
}
