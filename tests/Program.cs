using System;
using System.IO;
using System.Linq;
using Tilekin;

void Check(bool ok) { if(!ok) throw new Exception("Failed"); }
var patch=new Patch();
for(int m=0;m<256;m++){
 int k=Connections.Index(m,-5,5,73);
 Check(Connections.Mask(k)==Connections.Canonical(m));
}
Check(Enumerable.Range(0,256).Select(Connections.Canonical).Distinct().Count()==47);
for(int i=0;i<12;i++){
 var r=Recipe.Preset(i);var forge=new PixelForge(r);var sheet=forge.Sheet(0);
 Check(sheet.All(x=>x>=0 && x<=0xffffff));
 Check(sheet.SequenceEqual(new PixelForge(Recipe.Preset(i)).Sheet(0)));
 if(r.Frames==4) Check(!sheet.SequenceEqual(forge.Sheet(1)));
 File.WriteAllBytes("sample"+i+".raw",patch.Render(sheet,r.seed).SelectMany(BitConverter.GetBytes).ToArray());
 File.WriteAllBytes("sheet"+i+".raw",sheet.SelectMany(BitConverter.GetBytes).ToArray());
}
Console.WriteLine("OK");
var all = Enumerable.Range(0,256).Select(i=>Math.Min(46,Connections.Index(i,0,0,0))).ToArray();
var sets=Enumerable.Range(0,12).Select(i=>{
 var r=Recipe.Preset(i);
 var g=new PixelForge(r);
 var frames=Enumerable.Range(0,r.Frames).SelectMany(g.Sheet).SelectMany(BitConverter.GetBytes).ToArray();
 File.WriteAllBytes("art"+i+".raw",frames);
 int[] choice=Enumerable.Range(0,108).Select(k=>Connections.Index(255,k%12,8-k/12,r.seed)).ToArray();
 int[] under=Enumerable.Range(0,108).Select(k=>Connections.Index(0,k%12,8-k/12,r.seed,true)).ToArray();
 return new {name=Recipe.Presets[i],surface=Recipe.Surfaces[r.surface],edge=Recipe.Borders[r.border],ground=Recipe.Surfaces[r.ground], detail=Recipe.Details[r.detail],frames=r.Frames,choice,under};
}).ToArray();
var maps=Enumerable.Range(0,5).Select(i=>{var map=new Patch();map.Reset(i);return map.paint;}).ToArray();
File.WriteAllText("demo.json",System.Text.Json.JsonSerializer.Serialize(new {sets,all,maps}));
for(int i=0;i<24;i++)
for(int j=0;j<8;j++)
for(int l=0;l<2;l++){
 var recipe=new Recipe{surface=i,ground=23-i,border=j,backdrop=l==0,seed=int.MinValue+i*10+j,detail=(j+i)%12,depth=j%5+1,density=100,roughness=100};
 var forge=new PixelForge(recipe);
 foreach(int f in Enumerable.Range(0,recipe.Frames)){
  var sheet=forge.Sheet(f);
  Check(sheet.Length==16384);
  Check(sheet.All(x=>x>=-1 && x<=0xffffff));
  if(!recipe.backdrop)Check(sheet.Skip(56*256).All(x=>x==-1) && sheet.Take(56*256).Any(x=>x>=0));
  else Check(sheet.All(x=>x>=0));
 }
}
var recipe2=Recipe.Preset(0);
var original=new PixelForge(recipe2).Sheet(0);
recipe2.ink[0].darkness=60;
var result=new PixelForge(recipe2).Sheet(0);
Check(!original.SequenceEqual(result));
Check(original.Skip(56*256).SequenceEqual(result.Skip(56*256)));
recipe2.ink[0].Reset();
Check(original.SequenceEqual(new PixelForge(recipe2).Sheet(0)));
recipe2.darkness=100;
Check(new PixelForge(recipe2).Sheet(0).All(x=>x==0));
Console.WriteLine("Passed 384 configuration combinations, 256 masks, palette isolation, reset and black output.");
