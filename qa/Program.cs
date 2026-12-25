using Tilekin;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static Tilekin.PartType;
int checks=0;
void Check(bool ok,string note="") { if(!ok)throw new Exception(note); checks++; }
void Save(string name,int[] a)=>File.WriteAllBytes(name+".bin",a.SelectMany(BitConverter.GetBytes).ToArray());
for(int i=0;i<104;i++){
 var d=Library.Preset(i);d.Accept();var l=new Loom(d);var a=l.Sheet(0);var patch=new Patch();
 if(d.road)patch.Reset(1);
 if(d.view==View.Platformer)patch.Reset(2);
 Check(a.Length==64*256&&a.Any(x=>x>=0));Check(a.All(x=>x>=-1&&x<=0xffffff));
 var scene=Loom.Preview(d,patch,a,out int w);Save("qa/set"+i,scene);
}
for(int i=0;i<37;i++){var d=Library.Kit(0,i);d.Accept();Check(new Loom(d).Tile(46,0).Any(x=>x>=0),"kit "+i);}
foreach(var type in new[]{Surface,Edge,Decoration}){
 var variations=new HashSet<string>();
 for(int i=0;i<Library.Options(type).Length;i++){
 var d=Library.Preset(0);d.size=32;var p=Library.New(type,i);p.density=100;p.scale=80;p.placement=Placement.Center;
 d.parts.RemoveAll(a=>a.type==type);d.parts.Add(p);
 if(type==Decoration)d.parts.RemoveAll(a=>a.type!=type);
 var a=new Loom(d).Tile(type==Edge?0:46,0);Check(a.Any(x=>x>=0));variations.Add(string.Join(",",a));
 if(type==Decoration)Save("qa/stamp"+i,a);
 }
 Console.WriteLine(type+" "+variations.Count+" distinct of "+Library.Options(type).Length);}
Console.WriteLine("Checks "+checks);
var generated=new HashSet<string>();
for(int i=0;i<42;i++)
{
    var d=Library.Preset(0);d.effect=i;d.animate=true;d.size=24;d.frames=7;
    var loom=new Loom(d);var runs=Enumerable.Range(0,d.frames).Select(f=>string.Join(",",loom.Tile(0,f).Concat(loom.Tile(56,f)))).ToArray();
    Check(runs.Distinct().Count()>1,"motion "+i);generated.Add(string.Join("/",runs));
}
Console.WriteLine("Distinct animations "+generated.Count); Check(generated.Count==42);
Check(Enumerable.Range(0,78).Select(i=>string.Join(" ",Library.Scheme(i))).Distinct().Count()==78,"palette uniqueness");
foreach(int size in Library.Sizes)foreach(View v in Enum.GetValues<View>()){
 var d=Library.Preset(0);d.size=size;d.view=v;d.limit=8;
 var l=new Loom(d);var s=l.Sheet(0); Check(s.Length==size*size*64);
 Check(s.Where(x=>x>=0).Distinct().Count()<=8);
 Check(s.SequenceEqual(new Loom(d).Sheet(0)),"repeat");
 Check(Loom.Preview(d,new Patch(),s,out int w).Length==(v==View.Isometric?66:108)*size*size);
}
var masks=Enumerable.Range(0,256);
foreach(int m in masks){
  int k=Connections.Index(m,3,5,10);Check(Connections.Canonical(m)==Connections.Mask(k));
  int matches=0;
  for(int i=0;i<47;i++){bool ok=true;int mask=Connections.Mask(i);for(int j=0;j<8;j++){
    if((j&1)!=0&&((mask&(1<<(j-1)))==0||(mask&(1<<((j+1)&7)))==0))continue;
    if(((mask^m)&(1<<j))!=0)ok=false;
  }if(ok){matches++;Check(Connections.Mask(k)==mask);}}
  Check(matches==1);
}
var road=Library.Preset(1);road.Find(Base).visible=false;road.Find(Decoration).visible=false;
var roadLoom=new Loom(road);
foreach(int k in Enumerable.Range(0,47)){
 var a=roadLoom.Tile(k,0);int m=Connections.Mask(k);
 for(int side=0;side<4;side++)Check((a[new[]{8,143,248,128}[side]]>=0)==((m&(1<<(side*2)))!=0),"Road "+k+" side "+side);
}
var serial=new System.Text.Json.JsonSerializerOptions{IncludeFields=true,IgnoreReadOnlyProperties=true};
string Json<T>(T obj)=>System.Text.Json.JsonSerializer.Serialize(obj,serial);
var bp=Library.Preset(0);var locked=bp.Find(Surface);locked.locked=true;var prev=Json(locked);
var edge=bp.Find(Edge);edge.lockColor=true;string oldCol=Json(edge.colors);
bp.Shuffle(9);Check(prev==Json(locked));Check(oldCol==Json(edge.colors));
bp.frames=4;bp.pingPong=true;bp.holds[1]=2;
Check(string.Join(",",bp.Timeline())=="0,1,1,2,3,2,1,1","playback");
var canvas=PixelTools.Blank(8);PixelTools.Dab(canvas,0,0,12,3,true,true,true);
Check(canvas.pixels[63]==12);var ori=canvas.pixels.ToArray();
for(int i=0;i<4;i++)PixelTools.Transform(canvas,false,false,true);Check(canvas.pixels.SequenceEqual(ori));
PixelTools.Fill(canvas,4,4,8,false,false);Check(canvas.pixels[36]==8&&canvas.pixels[0]==12);
PixelTools.Fill(canvas,0,0,4,true,true);Check(!canvas.pixels.Contains(12));
PixelTools.Move(canvas,0,0,0,0,3,3,false);Check(canvas.pixels[0]==-1&&canvas.pixels[27]==4);
var edit=PixelTools.Blank(16);edit.cell=3;edit.frame=1;edit.pixels[0]=0xabc123;bp.edits.Add(edit);
Check(new Loom(bp).Tile(3,1)[0]==0xabc123&&new Loom(bp).Tile(3,0)[0]!=0xabc123);
bp.library.Add(canvas);
var clone=System.Text.Json.JsonSerializer.Deserialize<Blueprint>(Json(bp),serial);clone.Accept();
Check(Json(clone)==Json(bp));Check(new Loom(clone).Sheet(1).SequenceEqual(new Loom(bp).Sheet(1)));
var seasons=new HashSet<string>();
foreach(var s in Enum.GetValues<Season>())foreach(var p in Enum.GetValues<LightPhase>())seasons.Add(Json(new Loom(bp,s,p).Tile(0,0)));
Console.WriteLine("Distinct light/season pairs "+seasons.Count);Check(seasons.Count==16);
for(int i=0;i<26;i++)for(int j=0;j<37;j++){var spec=Library.Kit(i,j);spec.Accept();Check(new Loom(spec).Tile(46,0).Any(c=>c>=0));}
Console.WriteLine("Complete "+checks+" checks");
string JsonBundle<T>(T item)=>System.Text.Json.JsonSerializer.Serialize(item,new System.Text.Json.JsonSerializerOptions{IncludeFields=true});
var demoSets=Enumerable.Range(0,104).Select(i=>{
 var d=Library.Preset(i);
 var l=new Loom(d);
 Save("qa/atlas"+i,Enumerable.Range(0,d.Frames).SelectMany(l.Sheet).ToArray());
 int[] choice=Enumerable.Range(0,108).Select(j=>Connections.Index(255,j%12,8-j/12,d.seed)).ToArray();
 int[] under=Enumerable.Range(0,108).Select(j=>Connections.Index(0,j%12,8-j/12,d.seed,true)).ToArray();
 return new {name=Library.Biomes[i/4],mode=i%4,frames=d.Frames,choice,under,surface=Library.Materials[d.Find(Surface).choice],ground=Library.Materials[d.Find(Base).choice],edge=Library.Edges[d.Find(Edge).choice]};
}).ToArray();
var maps=Enumerable.Range(0,5).Select(i=>{var p=new Patch();p.Reset(i);return p.paint;}).ToArray();
File.WriteAllText("qa/demo4.json",JsonBundle(new {sets=demoSets,maps,all=Enumerable.Range(0,256).Select(i=>Math.Min(46,Connections.Index(i,0,0,0))).ToArray(),names=Library.Decorations}));
for(int i=0;i<78;i++)File.WriteAllText("qa/palette"+i+".json",JsonBundle(new {colors=Library.Scheme(i)}));
File.WriteAllText("qa/paletteNames.json",Json(Library.Schemes));
for(int i=0;i<37;i++){
 var d=Library.Kit(0,i);var l=new Loom(d);var map=new Patch();if(d.road)map.Reset(1);
 File.WriteAllText("qa/kit"+i+".json",JsonBundle(new{blueprint=d,map}));
 Save("qa/kit"+i,Enumerable.Range(0,d.Frames).SelectMany(l.Sheet).ToArray());
}
for(int i=0;i<26;i++){
 var sheets=Enumerable.Range(0,37).Select(j=>new Loom(Library.Kit(i,j))).ToArray();
 var world=Enumerable.Repeat(-1,512*288).ToArray();
 for(int layer=0;layer<4;layer++)for(int x=0;x<32;x++)for(int y=0;y<18;y++){
 int pick=BiomeLayout.At(layer,x,y,i);if(pick<0)continue;
 int mask=0;for(int j=0;j<8;j++)if(BiomeLayout.At(layer,x+Connections.Dx[j],y+Connections.Dy[j],i)==pick)mask|=1<<j;
 int cell=Connections.Index(mask,x,y,Library.Kit(i,pick).seed);
 var tile=sheets[pick].Tile(cell,0);
 for(int j=0;j<256;j++)if(tile[j]>=0)world[(16*(17-y)+j/16-(layer==2?4:0))*512+x*16+j%16]=tile[j];
 }
 Check(!world.Contains(-1),"world coverage");Save("qa/world"+i,world);
}
foreach(int n in Library.Sizes){
 var d=Library.Preset(0);d.size=n;var a=new Loom(d).Tile(46,0);
 for(int i=0;i<n;i++){Check(a[i]==a[n*(n-1)+i]);Check(a[i*n]==a[i*n+n-1]);}
}
foreach(Style style in Enum.GetValues<Style>()){
 var d=Library.StyleSet(style);d.Accept();Check(new Loom(d).Sheet(0).Any(c=>c>=0));}
Console.WriteLine(checks+" checks passed.");
for(int i=0;i<37;i++){
 using var json=System.Text.Json.JsonDocument.Parse(File.ReadAllText("qa/kit"+i+".json"));
 Check(json.RootElement.GetProperty("map").GetProperty("paint").GetArrayLength()==108);
 var design=System.Text.Json.JsonSerializer.Deserialize<Blueprint>(json.RootElement.GetProperty("blueprint"),serial);
 design.Accept();Check(new Loom(design).Sheet(0).SequenceEqual(new Loom(Library.Kit(0,i)).Sheet(0)));
}
for(int i=0;i<78;i++){
 using var json=System.Text.Json.JsonDocument.Parse(File.ReadAllText("qa/palette"+i+".json"));
 Check(json.RootElement.GetProperty("colors").GetArrayLength()==6);
}
Console.WriteLine(checks+" including JSON content checks.");
