using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        int terrainA,terrainB=1,terrainC=2,joinTurn,joinFrame,selectedBody;
        Texture2D junctionPreview;
        string junctionKey;
        static readonly string[] Looks5={"Clean","Natural","Rocky","Ruined","Overgrown"};
        void PlatformPanel()
        {
            var p=W.platform; int n=D.size;
            Title("Platform profiles");
            if(D.view!=View.Platformer)
            {
                Note("These settings only reshape platformer artwork.");
                if(Btn("Switch to platformer")){D.view=View.Platformer;D.road=false;p.enabled=true;}
                return;
            }
            p.enabled = Explain("Shape ledges", p.enabled, Toggle("Shape ledges",p.enabled));
            if(!p.enabled)Note("Turn on Shape ledges or choose a profile to apply geometry settings.");
            int look=GUILayout.SelectionGrid(-1,Looks5,3,Height(46));
            ProfileExample(look,Looks5);
            if(look>=0)
            {
                ApplyProfile(p,n,look);
            }
            PlatformFields(p,n);
        }
        static void ApplyProfile(PlatformOptions p,int n,int look)
        {
            p.enabled=true;p.overhang=new[]{0,3,0,1,5}[look];p.roots=new[]{0,3,0,0,5}[look];
            p.vines=new[]{0,1,0,2,7}[look];p.ends=look==0?LedgeEnd.Square:look==2||look==3?LedgeEnd.Broken:LedgeEnd.Round;
            p.underside=look==0?0:2;p.wallWidth=look==2?3:1;p.thickness=n-Math.Max(p.roots,p.vines);p.slope=0;p.ladder=false;p.cracks=look==3?90:0;
            p.left=look==2?0xb5b3b3:0x966249;p.right=look==2?0x464257:0x4c3340;
        }
        void PlatformFields(PlatformOptions p,int n)
        {
            if(Section("Ledge shape"))
            {
                p.thickness = Explain("Thickness", p.thickness, Slide("Thickness",p.thickness,0,n));
                p.ends = Explain("Ends", p.ends, (LedgeEnd)EditorGUILayout.EnumPopup("Ends",p.ends));
                p.overhang = Explain("Overhang", p.overhang, Slide("Overhang",p.overhang,0,n/2));
                p.roots = Explain("Roots", p.roots, Slide("Roots",p.roots,0,n));
                p.vines = Explain("Vines", p.vines, Slide("Vines",p.vines,0,n));
                p.underside = Explain("Under shade", p.underside, Slide("Under shade",p.underside,0,n/2));
                p.wallWidth = Explain("Side width", p.wallWidth, Slide("Side width",p.wallWidth,0,n/2));
                p.left = Explain("Left face", p.left, InkField("Left face",p.left));p.right = Explain("Right face", p.right, InkField("Right face",p.right));
                Note("0 thickness uses the full height. Leave space below the face for roots and vines.");
                p.floating = Explain("Island taper", p.floating, Toggle("Island taper",p.floating));
                Row();if(Btn("Generate islands")){p.enabled=p.floating=true;LedgeMap();view=0;}
                if(Btn("Mirror faces"))(p.left,p.right)=(p.right,p.left);End();
            }
            if(Section("Slope and access"))
            {
                p.slope = Explain("Rise %", p.slope, Slide("Rise %",p.slope,-100,100));
                Row();foreach(int grade in new[]{-100,-50,-25,0,25,50,100})if(Btn(grade.ToString()))p.slope=grade;End();
                p.ladder = Explain("Ladder", p.ladder, Toggle("Ladder",p.ladder));
                if(p.ladder){p.rungGap = Explain("Rung gap", p.rungGap, Slide("Rung gap",p.rungGap,2,10));p.rail = Explain("Rail", p.rail, InkField("Rail",p.rail));}
                p.oneWay = Explain("One-way", p.oneWay, Toggle("One-way",p.oneWay));
            }
            if(Section("Damage and collisions",false))
            {
                p.cracks = Explain("Crack depth %", p.cracks, Slide("Crack depth %",p.cracks,0,100));
                p.destructible = Explain("Breakable", p.destructible, Toggle("Breakable",p.destructible));
                if(p.destructible)W.weather.damageStages = Explain("Hits to break", W.weather.damageStages, Slide("Hits to break",W.weather.damageStages,1,10));
                if(Btn("Edit colliders and friction"))Jump(9);
            }
        }
        void BodyPanel()
        {
            if(Section("Collisions"))
            {
                D.collision = Explain("Default", D.collision, (Collision)EditorGUILayout.EnumPopup("Default",D.collision));
                var p=W.platform;
                p.autoCollider = Explain("Trace alpha", p.autoCollider, Toggle("Trace alpha",p.autoCollider));
                selectedBody = Explain("Shape", selectedBody, Slide("Shape",selectedBody,0,55));
                GUILayout.Label(PieceName(selectedBody));
                p.shapes[selectedBody] = Explain("Override", p.shapes[selectedBody], (ShapeCollision)EditorGUILayout.EnumPopup("Override",p.shapes[selectedBody]));
                Row();if(Btn("Copy to fills"))for(int i=46;i<56;i++)p.shapes[i]=p.shapes[selectedBody];
                if(Btn("Clear overrides"))Array.Clear(p.shapes,0,64);End();
                Note("Trace alpha fits opaque runs, including holes. Use a transparent Base for slopes. One-way applies to the generated Tilemap.");
            }
            if(Section("Friction and footsteps"))
            {
                W.customFriction = Explain("Use friction", W.customFriction, Toggle("Use friction",W.customFriction));
                if(W.customFriction)W.friction = Explain("Friction", W.friction, EditorGUILayout.Slider("Friction",W.friction,0,1));
                else draft.physicsMaterial = Explain("Material", draft.physicsMaterial, (PhysicsMaterial2D)EditorGUILayout.ObjectField("Material",draft.physicsMaterial,typeof(PhysicsMaterial2D),false));
                D.movement = Explain("Move factor", D.movement, EditorGUILayout.Slider("Move factor",D.movement,0,3));
                W.damage = Explain("Step damage", W.damage, EditorGUILayout.Slider("Step damage",W.damage,0,100));
                D.footstep = Explain("Surface name", D.footstep, EditorGUILayout.TextField("Surface name",D.footstep));
                draft.stepSound = Explain("Step sound", draft.stepSound, (AudioClip)EditorGUILayout.ObjectField("Step sound",draft.stepSound,typeof(AudioClip),false));
                draft.particles = Explain("Step effect", draft.particles, (GameObject)EditorGUILayout.ObjectField("Step effect",draft.particles,typeof(GameObject),false));
            }
            if(Section("Place objects",false))
            {
                draft.prop = Explain("Place prefab", draft.prop, (GameObject)EditorGUILayout.ObjectField("Place prefab",draft.prop,typeof(GameObject),false));
                if(draft.prop)
                {
                    draft.propChance = Explain("Frequency %", draft.propChance, Slide("Frequency %",draft.propChance,0,100));
                    draft.propSpacing = Explain("Min gap", draft.propSpacing, Slide("Min gap",draft.propSpacing,1,8));
                    W.propTop = Explain("Top only", W.propTop, Toggle("Top only",W.propTop));
                    W.propFlip = Explain("Mirror props", W.propFlip, Toggle("Mirror props",W.propFlip));
                }
                Note("Assign the visitor transform on World Effects in the scene. Your controller can receive movement, damage, climbing and ice via ITerrainVisitor.");
            }
        }
        void ClimatePanel()
        {
            var w=W.weather;
            if(Section("Weather in Play Mode"))
            {
                w.enabled = Explain("Enable", w.enabled, Toggle("Enable",w.enabled));
                Note("Build a sample or add World Effects to a painted Tilemap. Set Visitor to follow the player.");
                w.rain = Explain("Rain", w.rain, Slide("Rain",w.rain,0,100));w.wet = Explain("Wetness", w.wet, Slide("Wetness",w.wet,0,100));
                w.snow = Explain("Snow", w.snow, Slide("Snow",w.snow,0,100));
                w.buildup = Explain("Snow % / s", w.buildup, EditorGUILayout.Slider("Snow % / s",w.buildup,0,10));
                w.freeze = Explain("Ice", w.freeze, Toggle("Ice",w.freeze));w.wind = Explain("Wind", w.wind, Slide("Wind",w.wind,0,100));
                w.windSpeed = Explain("Wind speed", w.windSpeed, EditorGUILayout.Slider("Wind speed",w.windSpeed,0,6));
            }
            if(Section("Grass and growth",false))
            {
                w.growth = Explain("New grass", w.growth, Slide("New grass",w.growth,0,100));
                w.moss = Explain("Moss", w.moss, Slide("Moss",w.moss,0,100));w.corruption = Explain("Corruption", w.corruption, Slide("Corruption",w.corruption,0,100));
                w.spread = Explain("Spread", w.spread, Toggle("Spread",w.spread));
            }
            if(Section("Footprints and ripples",false))
            {
                w.footprints = Explain("Footprints", w.footprints, Toggle("Footprints",w.footprints));
                w.ripples = Explain("Ripples", w.ripples, Toggle("Ripples",w.ripples));w.bend = Explain("Bend grass", w.bend, Toggle("Bend grass",w.bend));
            }
            if(Section("Light and seasons",false))
            {
                w.glow = Explain("Glints", w.glow, Slide("Glints",w.glow,0,100));w.glowInk = Explain("Glow ink", w.glowInk, InkField("Glow ink",w.glowInk));
                w.seasonSeconds = Explain("Blend seconds", w.seasonSeconds, EditorGUILayout.Slider("Blend seconds",w.seasonSeconds,0,15));
            }
            if(Section("Atmosphere",false))
            {
                w.ambient = Explain("Effect", w.ambient, (Atmosphere)EditorGUILayout.EnumPopup("Effect",w.ambient));
                w.ambientColor = Explain("Color", w.ambientColor, InkField("Color",w.ambientColor));w.density = Explain("Coverage %", w.density, Slide("Coverage %",w.density,0,100));
            }
        }
        void TimePanel()
        {
            if(Section("Timeline"))
            {
                D.animate = Explain("Animate", D.animate, Toggle("Animate",D.animate));
                D.frames = Explain("Frames", D.frames, Slide("Frames",D.frames,1,16));D.fps = Explain("Speed", D.fps, Slide("Speed",D.fps,1,16));
                AnimationTiming();
            }
            if(Section("Playback"))
            {
                W.reverse = Explain("Reverse", W.reverse, Toggle("Reverse",W.reverse));
                W.phase = Explain("Start offset", W.phase, Slide("Start offset",W.phase,0,D.Timeline().Length-1));
                W.rest = Explain("Rest ticks", W.rest, Slide("Rest ticks",W.rest,0,64));
                W.delay = Explain("Extra rest ≤", W.delay, Slide("Extra rest ≤",W.delay,0,32));
                W.playChance = Explain("Repeat %", W.playChance, Slide("Repeat %",W.playChance,1,100));
                W.chance = Explain("Active %", W.chance, Slide("Active %",W.chance,0,100));
                W.trigger = Explain("Playback", W.trigger, (TriggerMode)EditorGUILayout.EnumPopup("Playback",W.trigger));
                Note("Active % selects which cells animate. Contact uses World Effects. Repeat % adds a stable pause of up to four cycles per cell. Flow wave uses the X and Y offset instead of random starts.");
            }
            if(Section("Wind and flow",false))
            {
                W.gust = Explain("Wind gusts", W.gust, Toggle("Wind gusts",W.gust));W.continuous = Explain("Flow wave", W.continuous, Toggle("Flow wave",W.continuous));
                if(W.gust||W.continuous)
                {
                    W.flowX = Explain("Ticks right", W.flowX, Slide("Ticks right",W.flowX,-8,8));W.flowY = Explain("Ticks up", W.flowY, Slide("Ticks up",W.flowY,-8,8));
                    if(Btn("Align flow speed")){D.speedVariation=0;W.delay=0;W.playChance=100;D.syncStart=true;}
                }
            }
            if(Section("Layer movement",false))
            {
                active = Explain("Layer", active, Choose("Layer",active,LayerNames()));
                P.cycles = Explain("Loops", P.cycles, Slide("Loops",P.cycles,0,8));
                P.travelX = Explain("Travel X", P.travelX, Slide("Travel X",P.travelX,-D.size,D.size));
                P.travelY = Explain("Travel Y", P.travelY, Slide("Travel Y",P.travelY,-D.size,D.size));
                Note("Loops affect moving materials, foam and decorations. Travel moves artwork and decorations. Set 0 loops to freeze a layer.");
            }
            if(Section("Motion mask and import",false))
            {
                Row();if(Btn("Draw motion mask"))DrawOn(W.motionMask.Valid?W.motionMask.Copy():PixelTools.Blank(D.size));
                using(new EditorGUI.DisabledScope(!HasCanvas)){if(Btn("Apply canvas"))W.motionMask=Scratch();}End();
                if(W.motionMask.Valid){Row();if(Btn("Invert motion mask"))Invert(W.motionMask);if(Btn("Clear mask"))W.motionMask=new Bitmap();End();}
                if(Btn("Import animated PNG strip or grid"))Run(()=>ImportStrip(false));
                if(W.sequence.Count>0 && Btn("Remove source sequence"))W.sequence.Clear();
                if(Btn("Frame timing and effects"))BackTo(2);
            }
        }

        void Onions(Rect r)
        {
            if(!onion || D.Frames<2)return;
            int ghost=(frame+D.Frames+(showNext?1:-1))%D.Frames;
            string key=cell+"/"+ghost+"/"+D.size;
            if(!onionTex||onionKey!=key)
            {
                if(onionTex)DestroyImmediate(onionTex);
                onionTex=Texture(new Loom(D).Tile(cell,ghost),D.size);
                onionKey=key;
            }
            var old=GUI.color;float opacity=onionAlpha*.01f;
            if(pulseGhosts&&!reduceMotion)opacity*=.56f+.44f*Mathf.Cos((float)EditorApplication.timeSinceStartup*4);
            GUI.color=showNext?new Color(1,.6f,.5f,opacity):new Color(.4f,1,1,opacity);
            GUI.DrawTexture(r,onionTex);
            if(bothGhosts&&D.Frames>2)
            {
                int other=(frame+D.Frames+(showNext?-1:1))%D.Frames;
                GUI.color=showNext?new Color(.4f,1,1,opacity):new Color(1,.6f,.5f,opacity);
                GUI.DrawTexture(r,Thumb(5000+cell+64*other,()=>Texture(new Loom(D).Tile(cell,other),D.size)));
            }
            GUI.color=old;
        }
        void OnionPanel()
        {
            Title("Onion skin");
            onion=Toggle("Show ghost",onion);
            if(onion&&D.Frames<2)Note("Enable animation and add a second frame to see a ghost.");
            if(onion){pulseGhosts=Toggle("Pulse ghost",pulseGhosts);bothGhosts=Toggle("Both sides",bothGhosts);if(!bothGhosts)showNext=Toggle("Next frame",showNext);onionAlpha=Slide("Opacity",onionAlpha,5,90);}
            Row();
            if(Btn("Previous cel")&&ConfirmCanvas()){frame=(frame+D.Frames-1)%D.Frames;LoadTile();}
            if(Btn("Next cel")&&ConfirmCanvas()){frame=(frame+1)%D.Frames;LoadTile();}End();
            if(Btn("Duplicate canvas to next frame"))
            {
                if(Frozen(cell)){ShowNotification(new GUIContent("Unlock in Tiles first"));return;}
                frame=(frame+1)%D.Frames;
                D.edits.RemoveAll(e=>e.cell==cell&&e.frame==frame);
                var copy=Scratch(cell);copy.frame=frame;D.edits.Add(copy);
            }
            Row();if(Btn("Linked artwork"))Jump(8);if(Btn("Masks"))Jump(2);if(Btn("Animation"))Jump(6);End();
        }

        void SheetImportPanel()
        {
            Title("Extract a sheet");
            Note("Use the design pixel size. A Tilekin sheet has 8 or 20 columns. A strip or grid contains up to 16 source frames, read across then down.");
            if(Btn("Import Compact or Hollow PNG"))Run(()=>ImportStrip(true));
            if(Btn("Unpack arbitrary grid to library"))Run(()=>ImportStrip(false,true));
        }
        void ImportStrip(bool sheet,bool library=false)
        {
            var file=EditorUtility.OpenFilePanel("Import artwork","","png");if(file.Length==0)return;
            if(new FileInfo(file).Length>64000000)throw new IOException("Use a PNG smaller than 64 MB.");
            var tex=new Texture2D(2,2);
            try
            {
                if(!tex.LoadImage(File.ReadAllBytes(file)))throw new IOException("Choose a PNG file.");
                var art=Unpack(tex,D.size,sheet,library);
                if(library){D.library.AddRange(art);return;}
                ArchiveAdvanced();
                if(sheet)
                {
                    D.edits.Clear();D.edits.AddRange(art);
                    D.sourceFrames=0;D.order=Array.Empty<int>();D.frames=art.Length/64;D.animate=D.frames>1;
                    var bg=D.Find(PartType.Base);bool has=art.Any(t=>t.cell>=56&&t.pixels.Any(c=>c>=0));
                    if(bg==null&&has)D.parts.Insert(0,Library.New(PartType.Base));
                    if(bg!=null)bg.visible=has;
                }
                else
                {
                    var next=SingleTile.Create(art[0],D.size,CurrentLayout,edgeChoice);
                    next.frozen=D.frozen??new System.Collections.Generic.List<Bitmap>();
                    next.tools.sequence.AddRange(art);next.frames=art.Length;next.animate=true;
                    draft.design=next;ResetPanels();Jump(6);
                }
                frame=0;Invalidate();
            }
            finally{DestroyImmediate(tex);}
        }
        internal static Bitmap[] Unpack(Texture2D tex,int n,bool sheet,bool library)
        {
            int cols=tex.width/n,rows=tex.height/n;
            if(tex.width%n!=0||tex.height%n!=0||cols<1||rows<1||
                (sheet?((cols!=8&&cols!=20)||rows%8!=0||rows>128):cols*rows>(library?1024:16)))
                throw new IOException("Check tile size, grid columns and frame count. Use a sheet without gutters.");
            var layout=cols==8?SheetLayout.Compact:SheetLayout.Hollow;
            var data=tex.GetPixels32();var result=new Bitmap[sheet?rows*8:cols*rows];
            for(int i=0;i<result.Length;i++)
            {
                int col=sheet?layout.Column(i%64):i%cols,row=sheet?i/64*8+layout.Row(i%64):i/cols;
                var b=result[i]=PixelTools.Blank(n);b.name="Tile "+(i+1);
                if(sheet){b.cell=i%64;b.frame=i/64;}
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    var c=data[(tex.height-1-row*n-y)*tex.width+col*n+x];
                    b.pixels[y*n+x]=c.a<128?-1:c.r<<16|c.g<<8|c.b;
                }
            }
            return result;
        }
    }
}
