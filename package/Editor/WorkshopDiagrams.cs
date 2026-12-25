using System;
using System.Linq;
using UnityEngine;
using static Tilekin.Connections;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        Comparison PhysicsExample(Blueprint d,string key,bool demo)
        {
            int id=demo?0:selectedBody;
            var tile=new Loom(d).Tile(id,0);int n=d.size;
            if(key=="Shape"||key=="Default"||key=="Override"||key=="Trace alpha")
            {
                var p=d.tools.platform;
                var mode=key=="Default"?ShapeCollision.Inherit:p.shapes[id];
                bool trace=demo||mode==ShapeCollision.Silhouette||mode==ShapeCollision.Inherit&&key!="Default"&&p.autoCollider;
                bool box=mode==ShapeCollision.Box||mode==ShapeCollision.Inherit&&d.collision==Collision.Grid;
                bool Solid(int x,int y)
                {
                    if(trace)return tile[y*n+x]>=0;
                    if(box)return true;
                    if(mode!=ShapeCollision.Inherit||d.collision!=Collision.Polygon)return false;
                    float u=(x+.5f)/n,v=1-(y+.5f)/n;bool inside=false;var a=d.polygon;
                    for(int i=0,j=a.Length-2;i<a.Length;j=i,i+=2)
                        if((a[i+1]>v)!=(a[j+1]>v)&&u<(a[j]-a[i])*(v-a[i+1])/(a[j+1]-a[i+1])+a[i])inside=!inside;
                    return inside;
                }
                var overlay=GridImage(n,(x,y)=>Solid(x,y)?Teal:Deep);
                return new Comparison(tile,overlay,"Piece",overlay.Contains(Teal)?"Collider":"None");
            }
            if(key=="Frequency %"||key=="Min gap"||key=="Top only"||key=="Mirror props"||key=="Place prefab")
            {
                var fill=Fit(tile,6);var floor=GridImage(48,(x,y)=>y<12?Deep:fill[x%6+y%6*6]);
                var placed=(int[])floor.Clone();
                var points=new System.Collections.Generic.List<Vector2>();
                for(int y=2;y<8;y++)for(int x=0;x<8;x++)
                {
                    int h=Hash(x,y,d.seed);
                    var pos=new Vector2(x,y);
                    if(!demo&&draft.prop&&(h%100>=draft.propChance||d.tools.propTop&&y!=2||
                        points.Any(p=>Vector2.Distance(p,pos)<draft.propSpacing)))continue;
                    if((demo||!draft.prop)&&(x+y)%3!=0)continue;
                    points.Add(pos);
                    int k=(y*6-2)*48+x*6+2;
                    for(int j=0;j<6;j++)placed[k+j*48]=Lemon;
                    placed[k+((d.tools.propFlip||demo)&&h%2==0?-1:1)]=Pink;
                }
                return new Comparison(floor,placed,"Ground","Example");
            }
            int[] Track(float amount,int color)=>GridImage(24,(x,y)=>y>14?tile[(x*n/24)+(y-15)*n/9*n]:
                y>=9&&y<=11&&x>1&&x<=1+amount*20?color:y<=12&&y>=8?0x344451:Deep);
            if(key=="Step damage")return new Comparison(Track(1,Teal),Track(1-(demo?.6f:d.tools.damage*.01f),Pink),"100 HP","Example");
            if(key=="Move factor")return new Comparison(Track(1f/3,Teal),Track(demo?.75f:d.movement/3,Lemon),"1×","Movement");
            if(key=="Step sound"||key=="Step effect")
            {
                var ground=Fit(tile,24);
                return new Comparison(ground,t=>GridImage(24,(x,y)=>{
                    int r=(x-12)*(x-12)+(y-12)*(y-12);
                    return Math.Abs(Math.Sqrt(r)-t*10%12)<1&&(key=="Step sound"||x%3==0)?Lemon:ground[y*24+x];
                }),"Step","Example");
            }
            if(key=="Surface name")return ListExample(4,i=>i==1,false);
            return new Comparison(Track(1,Teal),Track(1-(demo?.7f:d.tools.friction),Lemon),"Slide","Diagram");
        }
        static Comparison ListExample(int count,Func<int,bool> include,bool compact)
        {
            int n=Mathf.Clamp(count,1,10);
            int[] List(bool selected)
            {
                int row=0;
                var image=Enumerable.Repeat(Deep,32*32).ToArray();
                for(int i=0;i<n;i++)
                {
                    bool flag=include(i);
                    if(selected&&compact&&!flag)continue;
                    int y=row++*30/n+1;
                    for(int x=2;x<30;x++)for(int j=0;j<Math.Min(30/n-1,6);j++)
                        image[(y+j)*32+x]=selected&&flag?Lemon:x<7?FillColors[i]:0x435968;
                }
                return image;
            }
            return new Comparison(List(false),List(true),"All",compact?"Filtered":"Selected");
        }
        Comparison ExportExample(Blueprint d,string key,bool demo)
        {
            var tile=new Loom(d).Tile(0,0);
            if(key=="Lighting PNGs"||key=="Emission min")
            {
                int threshold=demo?135:d.tools.threshold;
                var emission=tile.Select(c=>c<0?-1:((c>>16)*3+(c>>8&255)*6+(c&255))/10>=threshold||c==d.tools.weather.glowInk?c:0).ToArray();
                return new Comparison(tile,emission,"Color","Emission");
            }
            var sample=Fit(tile,32);
            if(key=="Separate maps")
            {
                var stack=GridImage(32,(x,y)=>{
                    int h=y-Math.Abs(16-x)/2;
                    if(h<2||h>24||x<2||x>=30)return Deep;
                    return h<9?0x7fc657:h<17?0xc8854d:0x3badd1;
                });
                return new Comparison(sample,stack,"Combined","Layers");
            }
            if(key=="Settings JSON")
                return new Comparison(sample,GridImage(32,(x,y)=>x<5||x>26||y<2||y>29?Deep:
                    y%4<2&&x>7&&x<23-y%5?0x245446:Teal),"Art","Settings");
            if(key=="Existing brush"&&updateTarget&&updateTarget.profile)
                return new Comparison(new Loom(updateTarget.profile.design).Tile(0,0),tile,"Existing","Draft");
            if(key=="Painted map")return WeatherExample(d,"Rain",true);
            int size=demo?16:Mathf.RoundToInt(liveWidth/20);
            return new Comparison(sample,GridImage(32,(x,y)=>x>1&&x<2+size&&y>2&&y<3+size?
                sample[(y-3)*32/size*32+(x-2)*32/size]:Deep),"Tile","Example");
        }
        Comparison LibraryExample(Blueprint d,string key,bool demo)
        {
            if(key=="First layer"||key=="Last layer")
            {
                int first=demo?2:active,last=demo?5:Math.Max(groupEnd,first);
                int n=Math.Min(10,d.parts.Count),offset=Math.Max(0,Math.Min(first,d.parts.Count-n));
                return ListExample(n,i=>i+offset>=first&&i+offset<=last,false);
            }
            if(key=="Change"||key=="Roll seed")
            {
                var next=Suggest(d,demo?7:rollFields,demo?5:patchSeed);
                return new Comparison(new Loom(d).Tile(0,0),new Loom(next).Tile(0,0),"Current","Suggestion");
            }
            if(key=="Compare tile"||key=="Mark changes"||key=="Saved")
            {
                if(!demo&&miniatures.Count>=2&&miniatures[0]&&miniatures[1])
                {
                    int[] Read(int i)
                    {
                        var tex=miniatures[i];var data=tex.GetPixels32();
                        return GridImage(tex.width,(x,y)=>{
                            var c=data[(tex.height-1-y)*tex.width+x];
                            return c.a==0?-1:(c.r<<16|c.g<<8|c.b);
                        });
                    }
                    return new Comparison(Read(0),Read(1),"Saved",compareDiff?"Changes":"Current");
                }
                var tile=new Loom(d).Tile(0,0);
                return new Comparison(tile,tile.Select((c,i)=>i%7==0?Pink:c).ToArray(),"Example","Changes");
            }
            return ListExample(6,i=>i==1||i==4,key=="Search"||key=="Favorites only");
        }
    }
}
