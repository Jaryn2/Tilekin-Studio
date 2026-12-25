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

int originalChecks = checks;
var patchStyle = new Patch();
var model = Library.Preset(0);
var beforeStyle = new Loom(model).Sheet(0);
Save("qa/look0",Loom.Preview(model,patchStyle,beforeStyle,out _));
var stylesSeen = new HashSet<string>();
for (int index=0; index<ArtDirection.Names.Length; index++)
{
    model.look = ArtDirection.Example(index);
    var styled = new Loom(model).Sheet(0);
    Check(stylesSeen.Add(Json(styled)) && !styled.SequenceEqual(beforeStyle),"Distinct looks");
    Save("qa/look"+(index+1),Loom.Preview(model,patchStyle,styled,out _));
    var saved = System.Text.Json.JsonSerializer.Deserialize<Blueprint>(Json(model),serial);
    saved.Accept();
    Check(new Loom(saved).Sheet(0).SequenceEqual(styled),"Style round trip");
    model.look.enabled=false;
    Check(new Loom(model).Sheet(0).SequenceEqual(beforeStyle),"Style bypass");
}
var plain = ArtDirection.Blank(16);
plain.seamless=false;
int fillColor = plain.Find(Surface).colors[3];
Check(new Loom(plain).Tile(46,0).All(c=>c==fillColor));
Check(new Loom(plain).Tile(56,0).All(c=>c<0));
var painted = new PatternLayer();
painted.pixels[0]=4;
painted.inks[3]=0xff3388;
plain.look.layers.Add(painted);
var marks = new Loom(plain).Tile(46,0);
Check(marks.Count(c=>c==0xff3388)==4 && marks[8]==0xff3388,"Painted motif");
painted.inks[3]=0x44eeff;
Check(new Loom(plain).Tile(46,0)[8]==0x44eeff,"Ink link");
painted.driftX=8;
plain.animate=true; plain.effect=3;
Check(new Loom(plain).Tile(46,1)[2]==0x44eeff,"Pattern motion");
plain.animate=false; painted.driftX=0; painted.mark=Mark.Solid;
painted.zone=Zone.North;painted.band=1;
marks=new Loom(plain).Tile(0,0);
Check(marks[7]==0x44eeff && marks[7+15*16]==fillColor,"North mask");
Check(new Loom(plain).Tile(46,0).All(c=>c==fillColor),"Interior");
painted.zone=Zone.Surface;painted.blend=MixMode.Cutout;
Check(new Loom(plain).Tile(46,0).All(c=>c<0),"Cutout");
painted.visible=false;
plain.look.contour=Contour.Drawn;plain.look.depth=4;plain.look.repeats=1;plain.look.profile[7]=8;
marks=new Loom(plain).Tile(0,0);
Check(marks[7+16*3]<0 && marks[6+16*3]==fillColor && marks[7+16*4]==fillColor,"Custom silhouette");
Check(new Loom(plain).Tile(46,0).All(c=>c==fillColor),"Never cut internal seams");
painted.visible=true;painted.blend=MixMode.Normal;painted.mark=Mark.Painted;
painted.pixels[1]=7;
bool refused=false;
try { plain.Accept(); } catch(ArgumentException) { refused=true; }
Check(refused,"Invalid ink");
foreach (int size in Library.Sizes)
foreach (var mark in Enum.GetValues<Mark>())
{
    var d=ArtDirection.Blank(size);
    var p=new PatternLayer { mark=mark, across=2, down=2, width=52, stagger=true, warp=12 };
    Array.Fill(p.pixels,5);
    d.look.layers.Add(p); d.Accept();
    var tile=new Loom(d).Tile(46,0);
    Check(tile.Any(c=>c!=fillColor),mark+" "+size);
    Check(Enumerable.Range(0,size).All(i=>tile[i]==tile[i+size*(size-1)] && tile[i*size]==tile[i*size+size-1]),"Pattern seams");
}
foreach(var blend in Enum.GetValues<MixMode>())
foreach(var zone in Enum.GetValues<Zone>())
{
    var d=ArtDirection.Blank(16);d.look.layers.Add(new PatternLayer{mark=Mark.Solid,blend=blend,zone=zone});
    d.Accept();var pixels=new Loom(d).Sheet(0);
    Check(pixels.All(c=>c>=-1&&c<=0xffffff));
}
foreach(int gridSize in new[]{4,8,16,32})
{
    var source=PixelTools.Blank(gridSize);
    source.pixels[0]=0xffaa00;
    source.pixels[gridSize+1]=0xaabbcc;
    var layer=new PatternLayer { across=1,down=1 };
    layer.Resize(gridSize); layer.Trace(source); layer.Validate();
    Check(layer.pixels[0]>0 && layer.pixels[1]==0 && layer.inks[layer.pixels[0]-1]==0xffaa00,"Trace palette");
    var drawn=ArtDirection.Blank(Math.Max(8,gridSize));
    drawn.look.layers.Add(layer);
    var tile=new Loom(drawn).Tile(46,0);
    Check(tile[0]==0xffaa00 && tile[drawn.size/2]==fillColor,"Trace render");
    layer.zone=Zone.Background;
    Check(drawn.HasBackground && new Loom(drawn).Tile(56,0)[0]==0xffaa00,"Background export");
    layer.Resize(8);layer.Validate();Check(layer.pixels.Length==64);
}
Console.WriteLine((checks-originalChecks)+" style checks. "+checks+" total Studio checks.");

int previousChecks=checks;
foreach(int size in Library.Sizes)
{
    int[] material=Enumerable.Range(0,size*size).Select(t=>t%7==0?0x82b657:t%3==1?0x355a44:0x659746).ToArray();
    var original = new Bitmap(size,material);
    foreach (var style in Enum.GetValues<BorderStyle>())
    {
        var design=SingleTile.Create(original,size,0,style);
        design.Accept();
        var loomSingle=new Loom(design);
        Check(loomSingle.Tile(46,0).SequenceEqual(material),"Exact center");
        Check(loomSingle.Tile(56,0).All(c=>c<0),"Background");
        var tiles=new HashSet<string>();
        for(int k=0;k<47;k++)
        {
            var image=loomSingle.Tile(k,0);
            tiles.Add(Json(image));
            Check(image.Any(c=>c>=0),"Empty mask "+k);
        }
        Check(tiles.Count==47,"Distinct masks "+size+" "+style+" "+tiles.Count);
        Check(Json(design)==Json(System.Text.Json.JsonSerializer.Deserialize<Blueprint>(Json(design),serial)),"Tile round trip");
    }
    for(int kind=0;kind<4;kind++)
    {
        var design=SingleTile.Create(original,size,kind,BorderStyle.CutStone);
        design.single.variation=62;
        design.single.exactColors=true;
        var painter=new Loom(design);
        Check(painter.Sheet(0).SequenceEqual(new Loom(design).Sheet(0)),"Deterministic");
        if(kind==3) continue;
        int[][] tiles=Enumerable.Range(0,47).Select(k=>painter.Tile(k,0)).ToArray();
        Check(tiles.All(pixels=>pixels.All(c=>c==-1 || c==0x82b657 || c==0x355a44 || c==0x659746)),"Source palette");
        for(int m=0;m<256;m++)
        {
            var pixels=tiles[Math.Min(46,Connections.Index(m,0,0,0))];
            int mid=size/2;
            bool Active(int x,int y)=>pixels[y*size+x]>=0;
            Check(Active(mid,0)==((m&1)!=0) && Active(size-1,mid)==((m&4)!=0) &&
                  Active(mid,size-1)==((m&16)!=0) && Active(0,mid)==((m&64)!=0),"Connectivity "+m+" at "+size+" type "+kind);
        }
        for(int k=47;k<56;k++)
        {
            var variant=painter.Tile(k,0);
            Check(Enumerable.Range(0,size).All(i=>variant[i]==material[i]&&variant[size*i]==material[size*i] &&
                variant[size*i+size-1]==material[size*i+size-1] && variant[size*size-1-i]==material[size*size-1-i]),"Variation border");
        }
    }
    Check(material.SequenceEqual(original.pixels));
}
var full=Library.Preset(0);
var src=new Bitmap(16,new Loom(full).Tile(46,0));
Save("qa/source43",src.pixels);
var sample43=SingleTile.Create(src,16,0,BorderStyle.Tufted);
sample43.single.variation=65; sample43.randomFill=true;
var renderer43=new Loom(sample43);
Save("qa/sheet43",renderer43.Sheet(0));
Save("qa/map43",Loom.Preview(sample43,new Patch(),renderer43.Sheet(0),out _));
Console.WriteLine((checks-previousChecks)+" source checks. "+checks+" total.");
var match=SingleTile.Create(src,16,0,BorderStyle.Soft);
match.seamless=true;match.single.variation=75;match.single.fringe=0;
var matchedRenderer=new Loom(match);
for(int m=0;m<256;m++)
{
    var pixels=matchedRenderer.Tile(Connections.Index(m,0,0,0),0);
    if((m&4)!=0) Check(pixels[8*16+15]==src.pixels[8*16],"East seam");
    if((m&16)!=0) Check(pixels[15*16+8]==src.pixels[8],"South seam");
}
Console.WriteLine((checks-previousChecks)+" source checks including seams. "+checks+" total.");

// Classic's export enlarges every logical pixel. Compare complete sheets, not
// just a fill, so concave edges, background slots and stamp frames are covered.
int beforeTransfer=checks;
for(int index=0;index<Recipe.Presets.Length;index++)
for(int scale=1;scale<=4;scale++)
for(int flags=0;flags<8;flags++)
{
    var r=Recipe.Preset(index);
    r.scale=scale; r.seed+=flags*473; r.trim=(flags&1)!=0; r.decorate=(flags&2)!=0;
    r.backdrop=(flags&4)!=0; r.solid=(index%2)==0; r.speed=1+index;
    r.surface=(index*2+flags)%24; r.border=flags; r.detail=(index+flags)%12;
    r.hue+=20; r.saturation=-10; r.darkness-=12;
    r.ink[0].hue=35; r.ink[1].dye=0x117356; r.ink[2].custom[4]=0;
    r.ink[3].custom[3]=0x7a9e03; r.density=84;
    var bp47=ClassicTransfer.Create(r,"From Classic");
    Check(bp47.size==r.Size && bp47.seed==r.seed && bp47.Frames==r.Frames && bp47.fps==r.speed &&
        bp47.HasBackground==r.backdrop && (bp47.collision==Collision.Grid)==r.solid,"Classic settings");
    var pf=new PixelForge(r); var loom47=new Loom(bp47); int width47=128*scale;
    for(int f=0; f<r.Frames; f++)
    {
        var old=pf.Sheet(f); var next=loom47.Sheet(f);
        for(int y=0;y<width47;y++)for(int x=0;x<width47;x++)
            if(old[x/scale+y/scale*128]!=next[x+y*width47])
                throw new Exception($"Transfer mismatch at {index}, {scale}, {flags}, {f}, {x}, {y}");
        Check(next.Length==width47*width47);
    }
}
var editable=ClassicTransfer.Create(Recipe.Preset(0),"Edit");
var initial=new Loom(editable).Sheet(0);
editable.Find(Surface).colors[3]=0xff00ff;
var changed=new Loom(editable).Sheet(0);
Check(!initial.SequenceEqual(changed),"Transferred surface editable");
editable.parts.Add(Library.New(Outline));
Check(!changed.SequenceEqual(new Loom(editable).Sheet(0)),"Added layers visible");
editable.edits.Add(new Bitmap(16,Enumerable.Repeat(123,256).ToArray()){cell=0});
Check(new Loom(editable).Tile(0,0).All(v=>v==123),"Pixel overrides");
Console.WriteLine((checks-beforeTransfer)+" Classic transfer checks. "+checks+" total.");

int beforeLayout=checks;
foreach(var layout49 in new[]{SheetLayout.Hollow,SheetLayout.Compact})
{
    for(int k=0;k<64;k++)
        Check(layout49.Cell(layout49.Column(k),layout49.Row(k))==k,"Missing or aliased sheet cell");
    foreach(int tileSize in Library.Sizes)
    {
        var logical=Enumerable.Range(0,64*tileSize*tileSize).ToArray();
        var arranged=layout49.Arrange(logical,tileSize);
        for(int y=0;y<8;y++) for(int x=0;x<layout49.Columns;x++)
        {
            int id=layout49.Cell(x,y);
            bool exact=true;
            for(int j=0;j<tileSize;j++)for(int i=0;i<tileSize;i++)
            {
                int actual=arranged[(y*tileSize+j)*layout49.Columns*tileSize+x*tileSize+i];
                int expected=id<0?-1:(id/8*tileSize+j)*8*tileSize+(id%8)*tileSize+i;
                if(actual!=expected) exact=false;
            }
            Check(exact,"Rotated or shifted tile");
        }
    }
}
Check(SheetLayout.Hollow.Cell(3,3)==0 && SheetLayout.Hollow.Cell(0,0)==Connections.Index(28,0,0,0),"Hollow orientation");
Check(SheetLayout.Hollow.Cell(1,1)==Connections.Index(247,0,0,0),"Inside bend");
Console.WriteLine((checks-beforeLayout)+" layout checks. "+checks+" total.");

int beforeMotion=checks;
for(int preset=0;preset<12;preset++)
{
    var recipe=Recipe.Preset(preset);
    var renderer410=new PixelForge(recipe);
    var changes=new int[64];
    int[] frame0=renderer410.Sheet(0);
    for(int i=1;i<recipe.Frames;i++) MotionCells.Compare(frame0,renderer410.Sheet(i),16,changes);
    var moving=MotionCells.Moving(changes);
    for(int id=0;id<64;id++)
        Check(moving.Contains(id)==Enumerable.Range(1,recipe.Frames-1)
            .Any(f=>!renderer410.Tile(id,f).SequenceEqual(renderer410.Tile(id,0))),"Visible motion detection");
    if(preset==0) Check(moving[0]>=56,"Clover Cay should offer moving water");
    if(preset==6) Check(moving[0]>=46 && moving[0]<56,"Moon Marsh should offer a moving interior");
    if(recipe.Frames==1) Check(moving.Length==0,"Static terrain");
}
{
    const int seed410=237;
    var offsets=Enumerable.Range(-128,256).Select(x=>MotionCells.Offset(x,-7,0,seed410,8)).ToArray();
    Check(offsets.Distinct().Count()==8 && offsets.All(f=>f>=0 && f<8),"Use the full timeline");
    Check(offsets.SequenceEqual(Enumerable.Range(-128,256).Select(x=>MotionCells.Offset(x,-7,0,seed410,8))),"Stable after repaint");
    Check(!offsets.SequenceEqual(Enumerable.Range(-128,256).Select(x=>MotionCells.Offset(x,-7,0,seed410+1,8))),"Seed changes starting frames");
    Check(MotionCells.Offset(int.MinValue,int.MaxValue,-1,-53,1)==0,"Single frame");
    var original=Recipe.Preset(0);
    var motionDesign=ClassicTransfer.Create(original,"Motion");
    Check(!motionDesign.syncStart,"Random starts by default");
    original.syncStart=true;
    Check(ClassicTransfer.Create(original,"Motion").syncStart,"Keep synchronized starts in Advanced");
    var patch410=new Patch();
    var colored=Enumerable.Range(0,4).Select(f=>Enumerable.Repeat(f,128*128).ToArray()).ToArray();
    int[] FrameAt(int x,int y)=>colored[MotionCells.Offset(x,y,0,seed410,4)];
    motionDesign.size=16;
    int[] classicMap=patch410.Render(colored[0],seed410,FrameAt);
    int[] studioMap=Loom.Preview(motionDesign,patch410,colored[0],out int mapWidth,FrameAt);
    for(int x=0;x<12;x++) for(int row=0;row<9;row++)
    {
        int i=(row*mapWidth+x)*16, expected=MotionCells.Offset(x,8-row,0,seed410,4);
        Check(classicMap[i]==expected && studioMap[i]==expected,"Map preview uses Unity cell coordinates");
    }
}
Console.WriteLine((checks-beforeMotion)+" motion checks including offsets and previews. "+checks+" total.");

{
    int beforeRates=checks;
    var sample=new List<float>();
    for(int x=-128;x<128;x++)
    {
        float rate=MotionCells.Rate(5,10,x,-37,1,72);
        sample.Add(rate);
        Check(rate>=4.5f && rate<=5.5f,"Speed range");
        Check(rate==MotionCells.Rate(5,10,x,-37,1,72),"Stable speed");
        Check(MotionCells.Rate(5,0,x,-37,1,72)==5,"Opt out");
        Check(MotionCells.Rate(5,999,x,-37,1,72)==MotionCells.Rate(5,20,x,-37,1,72),"Clamp imported variation");
    }
    Check(sample.Distinct().Count()>240 && sample.Min()<4.55f && sample.Max()>5.45f,"Spread");
    Check(Math.Abs(sample.Average()-5)<.06f,"Centered around selected speed");
    Check(MotionCells.Rate(5,10,-1,2,0,72)!=MotionCells.Rate(5,10,-1,2,0,73),"Seed");
    Check(MotionCells.Rate(5,10,-1,2,0,72)!=MotionCells.Rate(5,10,-1,2,1,72),"Z layers");
    Check(MotionCells.Rate(0,20,int.MinValue,int.MaxValue,-1,72)==0,"Stopped playback");
    var source411=Recipe.Preset(0);
    Check(source411.speedVariation==0 && Library.Preset(0).speedVariation==0,"Existing timing preserved");
    source411.speedVariation=8;source411.syncStart=true;
    var advanced411=ClassicTransfer.Create(source411,"Speed");
    Check(advanced411.speedVariation==8 && advanced411.syncStart,"Independent timing settings");
    Console.WriteLine((checks-beforeRates)+" speed checks. "+checks+" total.");
}

{
    int first=checks;
    var d=ArtDirection.Blank(16);
    var tool=d.tools;
    var b=PixelTools.Blank(16);
    b.pixels[9]=0xd01337;
    for(int slot=0;slot<12;slot++)
    {
        b.cell=slot;tool.links.Clear();tool.links.Add(b.Copy());
        var renderer=new Loom(d);
        for(int id=0;id<64;id++)
        {
            int k=slot%4*2,m=Connections.Mask(id);
            bool a=(m&(1<<k))!=0,c=(m&(1<<((k+2)%8)))!=0,diag=(m&(1<<(k+1)))!=0;
            bool applies=slot<4?!a:slot<8?!a&&!c:a&&c&&!diag;
            Check((renderer.Tile(id,0)[9]==0xd01337)==applies,"Linked patch coverage");
        }
    }
    tool.links.Clear();b.cell=46;tool.locks.Add(b.Copy());tool.adjustments.Add(new Adjustment{light=-20});
    Check(new Loom(d).Tile(46,0)[9]==0xd01337,"Preserve ink above grading");
    tool.locks.Clear();tool.adjustments.Clear();
    int old=new Loom(d).Tile(46,0)[6];tool.from=old;tool.to=0xaabbcc;tool.replace=true;
    Check(new Loom(d).Tile(46,0)[6]==0xaabbcc,"Replace exact ink");
    tool.replace=false;tool.mix=95;tool.second=7*6;
    Check(new Loom(d).Tile(46,0)[6]!=old,"Mix two materials");
    tool.mix=0;d.seamless=false;d.parts[1].mask=b;
    var masked=new Loom(d).Tile(46,0);
    Check(masked.Count(x=>x>=0)==1,"Layer stencil alpha");
    var fill=new Distribution {weighted=true,separate=true};
    for(int x=-20;x<20;x++)for(int y=-20;y<20;y++)
    {
        int id=fill.Fill(x,y,104);
        Check(id>=46&&id<56&&id!=fill.Fill(x+1,y,104)&&id!=fill.Fill(x,y+1,104),"Separated fill");
    }
    fill.weights=new int[10];fill.weights[3]=1;
    Check(Enumerable.Range(0,128).All(x=>fill.Fill(x,-1,7)==49),"Single weighted slot");
    fill.weights[3]=0;Check(fill.Fill(1,0,23)==46,"Empty fill fallback");
    fill.patch=3;fill.separate=false;fill.weights=Enumerable.Repeat(10,10).ToArray();
    Check(fill.Fill(-1,-1,7)==fill.Fill(-3,-3,7),"Negative patch coordinates");
    int[] seam=Enumerable.Range(0,256).ToArray();
    Check(Workshop.Seams(seam,16,true)>0 && Workshop.Seams(seam,16,false)==0,"Seam fix");
    var surfaces=new[]{0x267231,0xe6bf56,0x1155aa}.Select(c=>new Bitmap(16,Enumerable.Repeat(c,256).ToArray())).ToArray();
    var rules=new[]{new PairRule{a=0,b=1,edge=BorderJoin.Fade},new PairRule{a=0,b=2,edge=BorderJoin.Foam}};
    var near=new[]{1,0,2,0,0,0,0,0};
    var join=Workshop.Join(surfaces,rules,0,near,16,0);
    Check(join[7]!=join[136] && join[127]!=join[136] && join[136]==0x267231,"Mixed junction");
    Check(!join.SequenceEqual(Workshop.Join(surfaces,rules,0,near,16,1)),"Animated foam");
    d=ArtDirection.Blank(16);d.view=View.Platformer;d.tools.platform.enabled=true;d.tools.platform.slope=100;
    int[] face=new Loom(d).Tile(0,0);
    Check(face[0]<0 && face[15]>=0 && face[240]>=0,"Slope orientation");
    d.tools.platform.slope=-100;
    Check(new Loom(d).Tile(0,0)[15]<0,"Reverse slope");
    d=SingleTile.Create(surfaces[0],16,0,BorderStyle.Soft);d.animate=true;d.frames=3;d.tools.sequence.AddRange(surfaces);
    d.tools.motionMask=b;int[] at0=new Loom(d).Tile(46,0),at1=new Loom(d).Tile(46,1);
    Check(at0[9]!=at1[9] && at0.Where((value,i)=>value!=at1[i]).Count()==1,"Motion stencil");
    d.tools.reverse=true;d.tools.rest=2;Check(d.Timeline().SequenceEqual(new[]{2,1,0,0,0}),"Reverse and rest");
    Console.WriteLine((checks-first)+" Workshop checks. "+checks+" total.");
}
{
    var d=ArtDirection.Blank(16);
    var mask500=PixelTools.Blank(16);mask500.pixels[9]=0xFFFFFF;
    d.parts[1].mask=mask500;
    Check(new Loom(d).Tile(46,0).Count(p=>p>=0)==2,"Seamless mirrors top stencil border");
    var s=d.tools;s.flowX=-1;s.flowY=2;s.continuous=true;
    for(int x=-33;x<33;x++)Check((s.Start(x,2,0,9,4,true)+3)%4==s.Start(x+1,2,0,9,4,true),"Flow wave");
    s.playChance=50;s.delay=11;
    Check(Enumerable.Range(-50,100).Select(x=>s.Pause(x,5,88,4)).Distinct().Count()>5,"Rest spread");
    Console.WriteLine("Workshop including flow • "+(checks-15220)+" assertions. "+checks+" total.");
}

{
    int start=checks;
    var rules=new RuleSettings();
    foreach(var layout52 in new[]{RuleLayout.EightNeighbors,RuleLayout.FourSides})
    {
        rules.layout=layout52;
        var all=rules.Automatic().ToList();
        Check(all.Count==(layout52==RuleLayout.EightNeighbors?47:16),"automatic rule count");
        for(int mask52=0;mask52<256;mask52++)
        {
            var chosen=all.Single(c=>c.Matches(mask52));
            Check(chosen.piece==rules.Resolve(mask52,out int _),"rule preview parity");
            int expected=Connections.Canonical(mask52|(layout52==RuleLayout.FourSides?170:0));
            Check(Connections.Mask(chosen.piece)==expected,"automatic neighbor shape");
        }
    }
    rules.custom.Add(new TileCondition{required=Connections.E,excluded=Connections.N,piece=54});
    rules.custom.Add(new TileCondition{required=Connections.E,piece=32});
    rules.layout=RuleLayout.CustomOnly;
    rules.fallback=20;
    for(int m=0;m<256;m++)
        Check(rules.Resolve(m,out _)==((m&4)==0?20:(m&1)==0?54:32),"custom priority and fallback");
    rules.custom[0].muted=true;
    Check(rules.Resolve(4,out _)==32,"muted rule");
    var classic52=Recipe.Preset(3);
    classic52.rules=rules;
    var copy52=ClassicTransfer.Create(classic52,"Rules").rules;
    copy52.custom[0].muted=false;
    Check(rules.custom[0].muted && copy52.Resolve(4,out _)==54,"Classic rules independent after transfer");
    rules.custom[0].excluded=4;
    bool rejected52=false;
    try {rules.Validate();} catch(ArgumentException){rejected52=true;}
    Check(rejected52,"conflicting rule masks");
    Console.WriteLine("Rule Tiles • "+(checks-start)+" assertions. "+checks+" total.");
}
{
    int baseline=checks;
    foreach(int size in Library.Sizes)
    {
        var design=Library.Preset(0);design.size=size;design.animate=true;design.frames=4;
        design.edits.Add(new Bitmap(1,new[]{0x112233}){frame=3,cell=46});
        design.holds[3]=5;
        var before=new Loom(design);
        int[][] original=Enumerable.Range(0,4).Select(i=>before.Sheet(i)).ToArray();
        StudioEditing.Remap(design,new[]{3,1,3,0,2});
        design.Accept();
        Check(design.holds[0]==5&&design.holds[2]==5,"duplicate duration");
        var after=new Loom(design);
        for(int j=0;j<5;j++)Check(after.Sheet(j).SequenceEqual(original[new[]{3,1,3,0,2}[j]]),"non-destructive reorder");
        StudioEditing.Remap(design,new[]{0,1,3,4});
        StudioEditing.Remap(design,new[]{0,-1,1,2,3});
        Check(new Loom(design).Sheet(1).All(c=>c<0),"insert blank");
        var keepFrames=Enumerable.Range(0,design.Frames).Select(i=>new Loom(design).Tile(6,i)).ToArray();
        StudioEditing.Freeze(design,6);
        for(int j=0;j<design.Frames;j++)Check(new Loom(design).Tile(6,j).SequenceEqual(keepFrames[j]),"retain each locked cel");
        var frozen=new Loom(design).Tile(6,2);
        design.brightness=-70;
        Check(new Loom(design).Tile(6,2).SequenceEqual(frozen),"render lock");
        StudioEditing.Freeze(design,6);
        Check(!new Loom(design).Tile(6,2).SequenceEqual(frozen),"unlock");
        Check(StudioEditing.SeamPixels(Enumerable.Repeat(0,size*size).ToArray(),size)==0);
    }
    var bits=new bool[108];StudioEditing.Paint(bits,12,9,0,107,2,true);
    Check(bits.All(b=>b));StudioEditing.Paint(bits,12,9,0,0,3,false);Check(bits.All(b=>!b));
    StudioEditing.Paint(bits,12,9,0,11,1,true);Check(bits.Count(b=>b)==12);
    for(int mask=0;mask<256;mask++)
    {
        Array.Clear(bits);
        for(int i=0;i<8;i++)bits[13+Connections.Dx[i]-12*Connections.Dy[i]]=(mask&(1<<i))!=0;
        Check(StudioEditing.Neighbors(bits,12,9,1,1)==mask,"sandbox neighbors");
    }
    var b7=PixelTools.Blank(8);b7.pixels[0]=23;StudioEditing.ResizeSelection(b7,0,0,0,0,1,1,3,3);
    Check(b7.pixels.Count(x=>x==23)==9&&b7.pixels[0]==-1);
    foreach(var mode in Enum.GetValues<LayerBlend>())
    for(int i=0;i<256;i++)
    {
        int rgb=StudioEditing.Composite(i*65793,0x7f00ff,mode);
        Check(rgb>=0&&rgb<=0xffffff,"blend "+mode);
    }
    Console.WriteLine("Studio editing • "+(checks-baseline)+" assertions. "+checks+" total.");
}
{
    int baseline=checks;
    foreach(int n in Library.Sizes)
    {
        var b=PixelTools.Blank(n);b.pixels[0]=b.pixels[n*n-1]=1;
        Check(PixelStrokes.Select(b,0,true,0).Count(t=>t)==1);
        Check(PixelStrokes.Select(b,0,false,0).Count(t=>t)==2);
        for(int k=0;k<8;k++)
        {
            var image=PixelTools.Blank(n);
            PixelStrokes.Draw((Stroke)k,0,1,n-1,n-2,40,0xabcdef,0x123456,(x,y,c)=>PixelTools.Dab(image,x,y,c,1,true,false,false));
            Check(image.pixels.Any(p=>p>=0)&&image.pixels.All(p=>p>=-1&&p<=0xffffff));
            if(k==6||k==7)Check(image.pixels[n]==0xabcdef&&image.pixels[n*n-n-1]==0x123456,"gradient");
        }
        var layers=new DrawingStack();
        layers.layers.Add(b);layers.layers.Add(b);layers.active=1;
        var top=b.Copy();top.pixels[0]=0xaffffc;
        layers.opacity.Add(100);layers.opacity.Add(0);Check(layers.Flatten(top).pixels[0]==1);
        layers.opacity[1]=100;Check(layers.Flatten(top).pixels[0]==0xaffffc);
        var d=Library.Preset(2);d.size=n;
        var baseTerrain=new Loom(d).Sheet(0);
        d.relief=new Relief{light=77,snow=50,turf=80,weathering=80,ramps=true,depth=2};
        Check(baseTerrain.SequenceEqual(new Loom(d).Sheet(0)));
        d.relief.enabled=true;var varied=new Loom(d).Sheet(0);
        Check(!baseTerrain.SequenceEqual(varied));Check(varied.SequenceEqual(new Loom(d).Sheet(0)));
        for(int mask=0;mask<256;mask++)
        {
            int rise=d.relief.Rise(mask);
            Check((mask&1)!=0?rise==0:rise==(((mask&4)!=0?1:0)-((mask&64)!=0?1:0)));
        }
    }
    Console.WriteLine("Studio 8 • "+(checks-baseline)+" assertions. "+checks+" total.");
}
