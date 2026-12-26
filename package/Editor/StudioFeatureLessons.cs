using UnityEngine;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        // IDs stay stable for navigation and replay. A Workshop step names the actual
        // field or button on its page. Other steps bind directly to a canvas or key.
        const int TerrainGroup=1,EffectsGroup=2,UnityGroup=3;
        const int OpenWorkshop=40,PlatformLayout=50,PreviewExport=160,PreviewPalette=161,
            AddPalette=162,CreatePalette=163,ChooseLine=180,DrawLine=181,ChooseBox=182,DrawBox=183,
            RunPlayer=190,JumpPlayer=191,ResetPlayer=192,EditLevel=193,
            LayerCopy=200,PatternStart=210,SavePoint=220,ViewHistory=221,SaveTemplate=222,ViewTemplates=223,
            SheetPreview=230,SamplePreview=231,MeasureSize=232;
        bool InspectorTour=>lesson>=LayerCopy&&lesson<SavePoint;
        bool OptionsTour=>lesson==SavePoint||lesson==SaveTemplate||lesson==MeasureSize;
        static bool UsesDraft(int first)=>first==PreviewExport||first==SavePoint||first==SheetPreview;
        static readonly string[] LessonGroups={"Start here","Terrain","Effects","Unity"};
        int lessonGroup;
        string practicePalette;
        bool WorkshopTour=>lesson>=0&&CurrentLesson.page>=0&&lesson!=PlatformLayout&&lesson!=OpenWorkshop;
        bool PreviewTour=>lesson==PlatformLayout||lesson==PreviewExport||lesson==AddPalette||lesson==CreatePalette;

        static Tutorial[] FeatureLessons()=>new[]{
            new Tutorial(TerrainGroup,0,40,0,StackGlyph,"Explore the Workshop","Blend two materials, simplify pixels and fix repeating seams.",
                ("","Open the Workshop","Click Workshop above the layer controls.","Materials is open. The small icons beside settings show examples."),
                ("Mix %","Mix in stone","Raise Mix % to blend a second material into the grass.","The surface mixes the two textures. The edges stay separate."),
                ("Block size","Make chunkier pixels","Move Block size a little to the right. Try 2 or 3.","Each block now shares one color. The tile size stays the same."),
                ("Outline","Trace the edges","Raise Outline to 1 or 2 pixels.","Look for a dark line around the outside of the terrain."),
                ("Repair seams","Match opposite edges","Check Repair seams to match the borders of repeating fills.","Opposite edges now share pixels unless locked."),
                ("Check all fill seams","Check the result","Click Check all fill seams to count remaining differences.","Zero differences means the tested fill borders match.")),
            new Tutorial(TerrainGroup,1,50,8,LayoutGlyph,"Make platformer tiles","Build floating islands with roots, slopes and one-way ledges.",
                ("","Choose the platform layout","Click Platform above the starting sets.","The map uses side-view tiles. Next takes you to Workshop → Shape."),
                ("Generate islands","Build a ledge map","Click Generate islands to lay out floating platforms.","Shape ledges and Island taper are on. Look at the ends."),
                ("Thickness","Leave room for roots","Drag Thickness near the middle to shorten the solid face.","The space below the face can hold roots and vines."),
                ("Roots","Grow roots","Raise Roots a few pixels. Look under the ledges.","Roots hang below exposed tiles."),
                ("Rise %","Make a slope","Move Rise % away from zero. Try 25 for a gentle climb.","A negative rise slopes in the opposite direction."),
                ("One-way","Allow jumps from below","Check One-way for the generated Tilemap.","Open Tutorials → Unity → Unity Tile Palette to export this set.")),
            new Tutorial(TerrainGroup,2,60,6,Sprout,"Place large details","Space out a sample stamp across several cells with World Effects.",
                ("Width in tiles","Scale the stamp","Change Width in tiles. Try 3 for a wide detail.","This sets the footprint of the sample stamp."),
                ("Gap","Leave breathing room","Change Gap to separate neighboring stamps.","More space leaves larger stretches of plain ground."),
                ("Chance %","Thin the pattern","Set Chance % near 30 for occasional accents.","Build a sample and run it in Unity to see World Effects.")),
            new Tutorial(TerrainGroup,3,70,1,Pen,"Recolor a tileset","Use one adjustment layer to change the mood of the whole set.",
                ("Hue","Shift the palette","Drag Hue away from the center to rotate all colors.","Look at the new colors in the ground and edges."),
                ("Saturation","Mute the colors","Move Saturation left for a softer palette.","Low saturation brings the colors closer to gray."),
                ("Warmth","Set the temperature","Move Warmth right for a warmer look or left to cool it.","Warmth shifts the balance between red and blue."),
                ("Grade","Compare the original","Uncheck Grade 1 to bypass your adjustments.","Check Grade 1 again to bring back your new palette.")),
            new Tutorial(TerrainGroup,4,80,7,GridGlyph,"Vary repeating fills","Weight the common tiles and scatter occasional details.",
                ("Paint a full test patch","Fill the map","Click Paint a full test patch to see more interior tiles.","Look at the middle where every tile has neighbors."),
                ("Use weights","Control the odds","Check Use weights to control how often each fill appears.","The connected brush now uses the ten fill weights."),
                ("Rare details","Make details rare","Click Rare details to favor the first few fills.","Higher weights make a fill more common. Zero excludes it."),
                ("Avoid repeats","Separate matching tiles","Check Avoid repeats to reduce identical neighbors.","Keep five or more nonzero weights for enough alternatives.")),
            new Tutorial(TerrainGroup,5,90,3,StackGlyph,"Blend a coastline","Shape the boundary between materials in the coastal starter.",
                ("Strength %","Blend the pair","Adjust Strength % and watch the transition example.","Strength controls how much of the border effect appears."),
                ("Depth","Widen the join","Drag Depth to change the width of the transition.","The same pair settings work in either direction."),
                ("Quarter turns","Check the corners","Change Quarter turns to rotate the test arrangement.","Check every direction before building a transition palette.")),
            new Tutorial(EffectsGroup,5,100,2,Sprout,"Light cliffs and snow","Give terrain depth with snow, directional light and shadows.",
                ("Snow caps","Dust the top","Raise Snow caps to cover exposed ground.","Snow collects along exposed edges."),
                ("Cliff depth","Reveal a cliff","Increase Cliff depth by a few pixels.","The edge now extends down into a cliff face."),
                ("Sun strength","Add contrast","Raise Sun strength to bring out the lit side.","Shading makes changes in direction easier to see."),
                ("Sun angle","Move the sun","Drag Sun angle and compare opposite edges.","Use one angle across sets to keep the lighting consistent.")),
            new Tutorial(EffectsGroup,7,110,0,6,"Add weather","Set up rain, wet surfaces and wind for Unity Play Mode.",
                ("Enable","Enable World Effects","Check Enable under Weather in Play Mode.","The generated sample can now run weather effects."),
                ("Rain","Start a shower","Increase Rain to set the intensity of the shower.","Rain controls falling drops in Play Mode."),
                ("Wetness","Darken wet ground","Change Wetness to adjust the surface independently.","You can leave wet ground after a shower ends."),
                ("Wind","Add a breeze","Raise Wind for movement across the terrain.","Build a sample and enter Play Mode to see the weather.")),
            new Tutorial(EffectsGroup,6,120,5,ClockGlyph,"Time a looping effect","Reverse a loop, add a pause and vary how often it plays.",
                ("Frames","Choose a loop length","Change Frames. Try 6 for a short cycle.","Frames controls how many images make up the loop."),
                ("Reverse","Run it backwards","Check Reverse to change the playback order.","The frame artwork stays intact."),
                ("Rest ticks","Pause between cycles","Add a few Rest ticks at the end of the loop.","More ticks give each cycle a longer pause."),
                ("Repeat %","Skip occasional loops","Lower Repeat % to make repeats less predictable.","A lower chance adds occasional gaps between cycles.")),
            new Tutorial(EffectsGroup,8,130,4,Pen,"Link edge artwork","Attach a pixel accent to the top and rotate it onto the sides.",
                ("Link canvas","Attach the sample","Click Link canvas to apply the gold mark to top edges.","All pieces with a matching top edge inherit the artwork."),
                ("Mirror X","Flip the mark","Click Mirror X to reverse the accent horizontally.","Every linked top edge updates together."),
                ("Rotate copies to all four directions","Cover every side","Click Rotate copies to all four directions.","Each side now has its own rotated copy.")),
            new Tutorial(EffectsGroup,9,140,8,LayoutGlyph,"Set up collisions","Fit colliders to pixels and set movement and damage values.",
                ("Trace alpha","Follow solid pixels","Check Trace alpha to follow opaque pixels.","Transparent holes stay open in traced collision shapes."),
                ("Move factor","Slow visitors down","Change Move factor. Try 0.7 for sticky ground.","Your controller can read this movement multiplier."),
                ("Step damage","Make a hazard","Raise Step damage to set a damage value for visitors.","Use ITerrainVisitor in your controller to handle the value.")),
            new Tutorial(EffectsGroup,11,150,9,FolderGlyph,"Compare designs","Save a local snapshot and try three variations in the Library.",
                ("Save snapshot","Keep an original","Click Save snapshot to add this sample to your local Library.","Restore snapshot can bring the saved design back."),
                ("Compare three variations","Generate alternatives","Click Compare three variations to preview three rolls.","The thumbnails show different takes on the selected tile."),
                ("Use 2","Try the middle version","Click Use 2 to apply the middle variation.","Your snapshot stays in the Library for comparison.")),
            new Tutorial(UnityGroup,-1,160,3,GridGlyph,"Unity Tile Palette","Preview your Advanced draft and create a new, paintable palette in Assets.",
                ("","Inspect your export","Click Export… to check your current Advanced set.","This is a preview. No palette has been created yet."),
                ("","Find the brushes","Click Tile Palette to preview the brush row and individual tiles.","Slot 1 connects terrain. Slot 3 holds rules when enabled."),
                ("","Choose a destination","Click Add to Tile Palette. This lesson only offers a new palette.","New palette selected. Click Next to review before writing files."),
                ("","Create Unity assets","Click Create new palette to write to Assets/Tilekin Exports, or Skip.","Select a Tilemap in Unity. Pick the first brush and paint in Scene view.")),
            new Tutorial(UnityGroup,10,170,5,FolderGlyph,"Choose export files","Configure extra maps, lighting sheets and settings before a build.",
                ("Separate maps","Split the output","Check Separate maps to separate generated Tilemaps.","Separate maps let you work with layers independently."),
                ("Lighting PNGs","Add lighting sheets","Check Lighting PNGs to include normal and emission sheets.","The extra sheets match the layout of your color sheet."),
                ("Settings JSON","Include settings","Check Settings JSON to include the settings file.","Build Unity set when ready. This lesson only changes settings.")),
            new Tutorial(UnityGroup,-1,180,9,GridGlyph,"Sketch a test map","Draw lines and rectangles in the sandbox without changing the draft map.",
                ("","Choose Line","Click Line below the test map.","Drag between two cells to draw a straight path."),
                ("","Connect two points","Drag across empty cells. Right-drag erases a line.","The terrain connects as you change the layout."),
                ("","Switch to Rectangle","Click Rectangle to block out a larger area.","Start in one corner and drag to the opposite corner."),
                ("","Block out a room","Drag across empty cells or right-drag to cut a hole.","Your test layout stays separate from the design map.")),
            new Tutorial(UnityGroup,-1,190,8,Lens,"Playtest a platformer","Run and jump across a sample level, then return to the map.",
                ("","Move across a ledge","Press A or D, or use the left and right arrows.","Try walking to the end of a platform."),
                ("","Try a jump","Press Space while standing on a platform.","Try moving and jumping together to cross a gap."),
                ("","Return to spawn","Click Reset below the level.","The player is back at the starting position."),
                ("","Edit the layout","Click Edit map to open the same level in the sandbox.","Change the platforms, then open Playtest to try again.")),
            new Tutorial(0,-1,200,6,StackGlyph,"Edit a layer","Duplicate a surface and blend a new tint into the original.",
                ("Duplicate","Copy the surface","Click Duplicate to place a copy above the original surface.","The new layer is selected. The one beneath it stays intact."),
                ("Hue","Tint the copy","Change Hue to shift the color of this layer.","Only the selected layer changes color."),
                ("Darkness","Adjust the shadows","Move Darkness right to darken the surface.","The edges and decorations keep their own colors."),
                ("Opacity","Blend the layers","Lower Opacity until the original surface shows through.","Raise Opacity to make the new tint stronger.")),
            new Tutorial(0,-1,210,5,Pen,"Style a pattern","Build a procedural wave texture and vary its spacing and shape.",
                ("+ Procedural","Add waves","Click + Procedural in Style to add a repeating texture.","The pattern sits over the material and under decorations."),
                ("Across","Change the spacing","Change Across to repeat the waves horizontally.","More repeats make a tighter pattern."),
                ("Warp","Bend the waves","Increase Warp to break up straight repeats.","Look for irregular bends across the surface."),
                ("Opacity","Soften the pattern","Lower Opacity to show more of the material underneath.","Save style lets you reuse this look on another set.")),
            new Tutorial(UnityGroup,-1,220,0,FolderGlyph,"Keep a save point","Save the current draft in History and make a reusable local preset.",
                ("","Save a checkpoint","Click Save checkpoint to record the current draft locally.","A checkpoint keeps this version available while you edit."),
                ("","Find your checkpoint","Click History in the Projects browser.","Restore reopens a checkpoint and backs up the current draft."),
                ("","Save a reusable preset","Click Save preset to keep a starting point for later.","This saves a local preset in the current project."),
                ("","Find your presets","Choose Presets to see your reusable designs.","Choose a preset and use Duplicate to work on a copy.")),
            new Tutorial(UnityGroup,-1,230,2,LayoutGlyph,"Preview a sprite sheet","Check the sheet and sample map, then measure the PNG before saving.",
                ("","Inspect the sheet","Click Sheet to see how the tiles and frames are arranged.","Each animation frame uses a separate group of rows."),
                ("","Compare the sample","Click Sample to see the tiles reassembled as a map.","Check corners and joins before saving the image."),
                ("","Measure the file","Click Measure PNG size to encode a preview in memory.","See the KiB PNG value above the button. Save PNG writes the sheet."))
        };

        void PreparePractice(int first)
        {
            switch(first)
            {
                case OpenWorkshop: W.second=9*6;break;
                case PlatformLayout: W.platform.enabled=false;break;
                case 60: W.variants.stamp=PracticeMark();W.weather.enabled=true;break;
                case 70: W.adjustments.Add(new Adjustment());break;
                case 90: CoastalSet(D);terrainA=0;terrainB=1;terrainC=2;joinTurn=0;break;
                case 100: D.relief=new Relief{enabled=true,light=45,depth=2};break;
                case 120: D.animate=true;paused=reduceMotion;break;
                case 130: link=0;Canvas(PracticeMark());break;
                case 140: D.collision=Collision.Polygon;break;
                case 150: rollFields=7;break;
                case ChooseLine: paintTool=0;mapCompare=false;break;
                case RunPlayer: ChangeLayout(2);LedgeMap();break;
                case LayerCopy: FocusLayer(D.parts.FindIndex(p=>p.type==PartType.Surface));break;
                case PatternStart: D.look=new ArtDirection{enabled=true};stylePage=0;break;
            }
        }
        Bitmap PracticeMark()
        {
            var b=PixelTools.Blank(D.size);
            int start=D.size*(D.size-3)+D.size/3;
            b.pixels[start]=b.pixels[start+1]=b.pixels[start-D.size]=0xffca58;
            b.pixels[start+2]=b.pixels[start-D.size+1]=0xfff7bc;
            return b;
        }
        void RevealFeature()
        {
            focusCanvas=false;deskControls=false;
            if(InspectorTour)
            {
                BackToDesign();advancedControls=true;
                GoTab(lesson<PatternStart?0:5);stylePage=0;rightScroll=Vector2.zero;
                return;
            }
            if(lesson>=SavePoint)
            {
                int destination=lesson<SheetPreview?Projects:Publish;
                if(destination==Projects){projectFilter="";onlyStars=false;}
                if(desk!=destination)ShowDesk(destination);
                if(destination==Projects)RefreshProjects();
                else {exchange=false;completion=null;}
                deskControls=OptionsTour;panelScroll=Vector2.zero;
                return;
            }
            if(lesson==PreviewPalette||lesson>=ChooseLine)
            {
                int target=lesson==PreviewPalette?Publish:lesson>=RunPlayer?Playtest:Sandbox;
                if(desk!=target)ShowDesk(target);
                if(target==Sandbox)
                {
                    mapZoom=1;mapPan=Vector2.zero;mapCompare=false;
                    if(lesson==DrawLine||lesson==DrawBox)paintTool=lesson==DrawLine?1:2;
                }
                if(target==Playtest)playStop=false;
                return;
            }
            BackToDesign();advancedControls=!PreviewTour;view=0;
            if(WorkshopTour)
            {
                Jump(CurrentLesson.page);
                SelectExample(CurrentLesson.keys[lessonIndex]);
            }
            else
            {
                GoTab(0);previewScroll=Vector2.zero;
                if(lesson==OpenWorkshop)workPage=0;
                if(lesson==PlatformLayout){foldShelf=false;showStartingSets=true;}
                if(lesson==PreviewExport)exportView=0;
            }
        }

        // If an earlier step was skipped, point at its prerequisite without
        // marking the current step complete or silently changing the draft.
        string RequiredControl()
        {
            if(InspectorTour&&lesson>PatternStart&&D.look.layers.Count==0)return "+ Procedural";
            if(!WorkshopTour)return null;
            if(CurrentLesson.page==1)
            {
                if(D.view!=View.Platformer)return "Switch to platformer";
                if(lesson>51&&!W.platform.enabled)return "Shape ledges";
            }
            if(CurrentLesson.page==3&&lesson!=73&&W.adjustments.Count>0&&!W.adjustments[0].visible)return "Grade";
            if(CurrentLesson.page==3&&W.adjustments.Count==0)return "Add adjustment";
            if(lesson>=100&&lesson<110&&D.relief?.enabled!=true)return "Shape and light";
            if(lesson>130&&lesson<=132&&W.links.Count==0)return "Link canvas";
            if(lesson==152&&options.Count<2)return "Compare three variations";
            return null;
        }
        void GuideSetting(string key,Rect r,bool changed)
        {
            if(lessonDone||!GUI.enabled)return;
            if(InspectorTour)
            {
                if(workshop||desk>=0||tab!=(lesson<PatternStart?0:5))return;
            }
            else if(!WorkshopTour||!watching||workPage!=CurrentLesson.page)return;
            string needed=RequiredControl();
            if(key!=(needed??CurrentLesson.keys[lessonIndex]))return;
            Spotlight(lesson,r);
            if(!changed)return;
            if(needed==null)LessonAction(lesson);
            else {revealPasses=RevealPassCount;Repaint();}
        }
    }
}
