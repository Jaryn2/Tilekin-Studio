# Studio 8 RC1

Start in **Tools → Tilekin → Studio**. Back up your project before updating.

## Getting started in RC1

Choose New project above Classic and Advanced. In a narrow tab, switch between Example and Set up. Scroll the choices while the next action stays at the bottom. Widen the tab to restore your preferred zoom.

Use Open file on Home to load a portable project or shared JSON. In a compact editor, choose More for portable saves and the export assistant. Save a portable project to keep unfinished pixels. Apply drawings in Pixels before exporting a sheet or saving a Unity design.

Check Projects → History after resuming a tutorial. The original return point stays available while you practice. Saving a checkpoint clears active library filters so you can find it immediately.

## New project and export tools

### Start a project

On Home, choose **New project**. Pick Adventure for islands and caves, Roads for connected paths, Platformer for ledges and Isometric for diamond tiles. Check the moving preview, choose your size and material, then open the layers or follow the export assistant. A previous Advanced draft gets a checkpoint. Classic stays separate. On narrow tabs, switch between Example and Customize.

### Try a ledge

Choose Platformer. Change the material and check the edges of the raised platforms. Grid collision is the starting point. The preview uses a square grid, including for isometric designs. Verify actual physics in a Unity scene.

### Compare four variations

In Advanced, open **Tools → Variations**. Name the current version, save it to a slot, then shuffle. Protect the seed or colors separately. Pick a slot to compare, open a working copy or restore just one field. Matching uses layer type and its order among layers of that type. Replacing a slot keeps the older record in History.

### Transfer a look

Open **Tools → Style library**. The thumbnails use your current map. Combine a pattern stack, layer ramps and Workshop finish. The finish carries pixel blocks, outline, levels, detail, brightness, contrast and temperature. Color locks protect the layer ramp, while global pattern and grading can still affect the result. Save a look to include it in a .tilekinstyles collection.

### Build a biome collection

Select several Studio Design assets in Unity’s Project window. Choose **Style copies of selected designs** to create new assets under Assets/Styled terrains. The source assets stay intact. Export saved looks to share all custom entries in one file. The six built-in examples stay local.

### Check the tiles

Open **Tools → Quality check**. Select a finding to see the affected piece when one is available. The checker looks for clear connection shapes, missing rule coverage, repeated fills, opposing border differences, polygon issues, missing references and frames that disappear. Inspect intentional art choices before accepting fixes. Color and alpha checks use the full fill on frame one and skip isometric borders.

### Preview a level

Open **Tools → Playtest**. Choose a character and frame, then generate a test level from a seed. Use WASD and Space. The jump guide estimates an unobstructed rightward jump. Pixel snap uses integer tile scaling. Camera sweep and parallax are preview effects. Save a PNG or record a two-second GIF with 16 frames. Keep the preview visible throughout.

### Choose an export

In **Tools → Export assistant**, choose Unity set. Native includes the Tilekin runtime for smart brushes and effects. **Unity Standard** generates fixed Unity tiles. Moving pieces need 2D Tilemap Extras. Enable Bake static tiles for still pieces without Extras. The sheet still contains all source frames. Use PNG sheet for artwork only.

### Paint the result

Select Open Tile Palette after export. Create or select a Grid with an active Tilemap. Choose the first connected brush in a native set or select individual Standard pieces. Paint a corner, erase the center and test the result in Play Mode. Standard tiles keep fixed shapes and the global collider. Custom rules, random timing, per-shape overrides, weather and editable designs require Native.

### Restore previous artwork

In **Tools → Project safety** choose a restore point by date and check the original path. Only native artwork updated in place with an identity record from Beta 6 or later can be restored automatically. Save changes first. A safety copy is created before replacement. Other project files and the current draft are separate. Inspect older backups manually.

### Find tools and control updates

Use Settings to save the panel widths, zoom and navigation of a named layout or filter keyboard shortcuts. Open Help to preview and edit diagnostic text before copying. Check for updates contacts the public GitHub API only on request. Include previews is off by default. This setting filters notifications only. Git updates still follow the selected branch.

[Installation, recovery and export help](Troubleshooting.md)

## What’s new in Beta 5

### Compare a change

Open Advanced and choose **Compare** above the map. Choose **Pin current set**, return to the editor and move a slider. Open Compare again. Drag the vertical divider, use its slider or choose **Side by side**. **Changed pixels** marks different pixels in pink when both images match in size and projection. To isolate a slider adjustment, choose **Show changes since** for the last captured control. Comparisons use the current map and frame 1. The pin lasts until you close the window.

### Try a different environment

Choose the map, season and time of day. Cycle daylight steps through four lighting phases. Scroll to zoom, Alt-drag to pan and choose Fit to reset. Place a player with the column, row and height controls. Collision outlines and matching adjacent fill IDs marked with an equals sign appear on the current side. These previews leave exported artwork unchanged.

### Compare Workshop settings

In Advanced, use **Tools → Workshop** for large sample tiles. Click a setting to see a related control or choose **Pair** to pick the second setting. Numbers show sample endpoints and descriptive captions show examples. Freeze stops the animated wipe. Use **Edit setting** to open that control in the editor. Switch off Relevant only to browse settings that require another option first.

### Customize faster

Right-click a Workshop slider to favorite it, open a lesson or pin a design. Double-click the slider label to restore its value from when you first opened that control on this design. An amber mark and reset arrow indicate an edit. **Apply and compare** saves a checkpoint before trying a combination. Check weather in Unity Play Mode with World Effects.

### Use the export assistant

Choose **Advanced → Tools → Export assistant**. Select a new Unity set, an existing palette, a PNG or another format. Set the layout and behavior. Presets store destination, folder, name template, layout, spacing, rules, lighting, split maps, JSON and default collision. Animation timing stays with the design. Other formats use a compact grid. Aseprite ignores spacing.

### Check the result

Review warnings, inspect the preview and read the file list. Only confirm an append when the correct palette is selected. Cancellation is available during generation before the palette is written. Unity may need to finish an individual import before the next cancellation point. Finish opens the palette, output folder or sample prefab. Quick export is still available in the editor.

### Keep your projects

Use **Projects** to name checkpoints and browse recent assets, History, Presets and visual Undo. Assign a local folder or tags under the selected record. Compare an Advanced version with the current draft before restoring. History includes rolling recovery copies. **File → Save portable project** embeds design pixels, imports, the current scratch bitmap, drawing layers and map. Unity prefabs, sounds and material links require the matching assets with their original GUIDs. A tracing reference is temporary.

### Learn at your own pace

Search across all 24 lessons by title, action or level. Each category recommends the next incomplete lesson. Durations are estimates. Turn on **Challenge** to practice without the pointer. **Show me** reveals a hint. Close a lesson with × and use Resume in Tutorials to reopen the latest unfinished practice snapshot in this project. Resuming backs up your current draft.

### Work across seams

Open **Pixels → Detach canvas** to draw in a second window. Keep Pixels open in the main editor to access the inspector. Turn on **Neighbors** and **Wrap** to draw through a seam with Pencil, Erase or Stamp. Mirror controls show axes. Use selection handles or one-pixel nudge buttons. Color previews are approximations and leave the original pixels intact. Reference and comparison controls include opacity and a draggable divider. With animation enabled, try Pulse ghost. Remap tools and strokes in Settings.

### Find help and samples

Choose **Search help** on Home to browse the installed guides and changelog. **Check for updates** sends a request to the public GitHub releases API only when clicked. It does not install anything. Copy diagnostics to the clipboard for support. In Examples, select designs to install as editable assets. Scene generation is a separate action.

### Control preview performance

Use Settings to change performance, reduce motion or clear the preview cache. Lower performance modes slow live slider refreshes and retain fewer rendered frames. Some animations still need all source frames to draw neighboring cells correctly.

## First launch

Open **Tools → Tilekin → Tutorials**. You can also choose **Choose a tutorial** on the welcome strip or **Tutorials** on Home. **Show me** brings a hidden control back. **Back** keeps your edits and **Skip** moves on. Close with × to keep editing. A tutorial shows Replay after you complete every action.

**Practice sets** open in your Advanced and Guided workspace. If you have an existing draft, confirm **Start practice** to checkpoint it first. Open Tutorials again and choose **Restore pre-tutorial draft** to return to the original set in this window. The current practice set gets a checkpoint too. After closing Unity, use **Projects → History → Before tutorial**. Save any design you want to keep as a Unity asset. Classic stays separate.

**Start here** covers your first tileset, drawing, water animation, Rule Tiles, layer editing and procedural patterns. Each tab tracks six lessons. The three-column view adapts to two columns or a single scrolling list as you resize the window.

**Terrain** covers Workshop materials, platformers, large details, color adjustments, weighted fills and coastlines. Try **Explore the Workshop** first. Mix stone into grass, change the pixel block size, add an outline and check the seams. The small icons next to settings show examples.

**Make platformer tiles** starts with a practice set. Click Platform, then Generate islands. Drag Thickness near the middle to leave space for roots. Adjust Roots and Rise %, then turn on One-way. Finish keeps your edited tiles in Advanced.

**Effects** covers cliff lighting and snow, weather, animation timing, linked edge artwork, collisions and comparing variations in the Library. Weather and large details need World Effects in Play Mode. The Library lesson saves a local snapshot when you click Save snapshot.

**Unity** covers Tile Palette export, optional output files, map drawing, platform playtesting, local save points and sprite sheet previews. Cards marked Current draft use your Advanced design. To bring a Classic design into these lessons, use Continue in Advanced first.

**Unity Tile Palette** uses your current Advanced draft. After the platformer lesson, go straight to this lesson to export your ledges. Click Export… and preview Tile Palette, then choose Add to Tile Palette and Next. The final **Create new palette** button writes a fresh folder under **Assets/Tilekin Exports** and opens the palette in Unity. Skip leaves the project without a new palette. To append to an existing palette, use Add to Tile Palette outside the lesson.

In Unity, select a matching Tilemap as the painting target. Select the first brush in the top row of the palette and paint in the Scene view. Try a strip of three tiles and erase the middle one to check the ends. The third slot holds the Rule Tile when enabled. If you only need the texture, use **Preview a sprite sheet** and click Save PNG after measuring it.

**Draw your own tile** starts with a blank square at your current pixel size. Fill it, choose a contrasting ink and draw a few small marks. Pick a new edge style, then paint or erase on the map to see the generated corners.

**Animate water** starts with four frames. Enable Animate and find a moving tile. Set the export FPS, hold a frame for extra ticks, turn on Random starts and try 5–10% speed variation. Press Play to compare neighboring tiles. Use Add to Tile Palette when you are ready to paint in Unity.

**Build a Rule Tile** starts on a grass sample. Enable rules, click the top neighbor, add the pattern, then change its output using the arrow or the piece list. Test the rule and paint on the separate test map. Earlier matching rules take priority. The exported Rule Tile uses the third slot in the top row.

**Your first tileset** works with your current design.

1. Click a highlighted starting set to replace the terrain. To keep the current set, choose Skip. An existing Advanced draft gets a Before tutorial checkpoint under Projects → History.
2. Click empty space on the map to paint. Right-click a filled cell to erase. Watch how neighboring edges change.
3. Choose a different color from the outlined row of swatches. On a small screen, switch to Preview to see the change.
4. Click Lock frames to protect the selected tile. Use Unlock later to change it again.
5. Click Tile Palette to inspect the layout. Finish leaves Export open. Previewing creates no files.

Choose **Examples** for an editable starting point. In Classic, choose **Continue in Advanced** to keep a separate copy. In Advanced, open **Tools** or use **More** on narrow tabs. Click **Editor** to return.

## Examples and scenes

Choose a thumbnail under **Examples**. Open an editable copy, or save your untitled Unity scene first and choose **Build Unity scene and palette**. The builder writes a new folder in Assets and leaves the current scene open. Open the generated scene to see its camera, terrain and palette assets. The separate Worlds download contains all ten scenes already built. Install Tilekin before importing it. Use either the download or the builder to avoid duplicates.

Try Enchanted Forest for growth, Volcanic Caverns for hot edges, Frozen Kingdom for snow, Tropical Islands for foam, Underground Dungeon for walls, Cyberpunk City for neon, Autumn Village for a road, Desert Ruins for erosion, Floating Islands for platforms and Isometric Garden for diamonds.

## Find and customize

Press **Cmd+K** on macOS or **Ctrl+K** on Windows in Advanced. Type a tool or setting and press Enter. Find also offers a glossary and a suggestion based on your design. Right-click a Workshop setting and choose Explain. Press Escape to leave a tool. In compact mode use Customize to see the controls.

In **Settings**, choose Beginner for Guided, Intermediate for visible tips or Expert for a sidebar and hidden previews. Drag a divider, collapse the starting sets or choose a Workshop layout and save one of three layouts. Select Blue and amber or High contrast, adjust scale, limit preview updates or reduce motion. Native fields follow Unity’s theme. Assign a key by pressing its current binding followed by a replacement. The initial number keys 1–9 open the first nine tools in order.

## Drawing

Click an unlocked piece in **Tiles**. Pick a stroke above Drawing layers. Drag from one corner to the opposite corner for a shape or gradient. Curve uses the Bend slider. The pixel-perfect option removes single-pixel elbows on thin freehand strokes without mirroring. Use Wand for adjacent areas or SameColor for all matching pixels, then choose the next stroke. Deselect before working outside the mask.

**Drawing layers** holds up to 12 local layers. Select a layer before drawing. Lower opacity to mix ink over the layers beneath it. Empty areas use ordered dithering for partial coverage because tiles use binary transparency. Load a square PNG under **Reference and comparison** to trace it and sample six inks. The before view compares against the loaded canvas. The reference is temporary. Save a component to use it as a stamp. Local layers are in the draft and checkpoints. Apply pixels writes a merged cel into the design. Save the design asset before switching projects.

## Exposed terrain

In **Workshop → Transitions**, switch on **Shape and light**. Hover a setting for an example. Grass and snow collect on exposed tops. Erosion chips the rim. Cliff depth darkens the lower face. Set Sun strength above zero before rotating the light. Blend amount scatters a second color over the terrain. **Blend selected surfaces** adds two materials to the transition editor. Configure their shared edge, then build the transition palette. Matching decorations replaces the current unlocked decoration layer.

On a platformer, **End slopes** cuts the exposed ends into ramps. Enable slope tracing to create Unity silhouettes when building a fresh set. Use **Inspect connections** for the visual neighbor editor. Locks keep their saved artwork.

## Playtest

Start in **Map → Play this map**. Click the game area. Use WASD or arrows, Space to jump in platform mode and R to respawn. In top-down mode walk on filled cells. In platformer mode stand on the tops of those cells. Use the moving platform to test a gap. Adjust size, speed, jump velocity, zoom, camera following, weather and light. Scroll to zoom or Alt-drag to pan.

This is an editor simulation with local grid and ramp collisions. It does not execute your MonoBehaviours, scene physics or materials. Its lighting and weather are previews. Isometric designs use a square inspection grid. Check your final Tilemap in Unity. **Edit map** returns to the test layout. Use **Read current sample** to replace that layout with your design map.

## Export for another tool

**Export → Other formats** writes a new folder. Pick a preset or All formats. Every choice includes Atlas.png and Atlas.json with spacing, frame order, sample occupancy and masks. This atlas uses eight columns and eight rows per frame. Spacing applies between cells. The Unity preview continues to show the chosen Unity layout. The regular Unity build includes optional normal, emission, height, occlusion and alpha maps.

**Tiled** opens Terrain.tsx with animation definitions on the first 64 cells. **Godot 4** loads Terrain.tres as a static TileSet containing every frame. Keep Atlas.png beside both resources. Assign playback and terrain rules inside the destination engine as needed. **Aseprite** opens a timed RGBA sheet with one merged layer and no padding. **PNG files and GIF** includes one file per piece per authored frame and a GIF for the selected tile. Exported engine files carry artwork, not Unity scripts or physics. A GIF uses a limited palette. Transparent pixels are either fully clear or opaque.

## Recovery and support

Save permanent assets with Save. Studio keeps a previous autosave and up to eight recovery copies in UserSettings/Tilekin/Studio/Recovery, spaced at least two minutes apart during a session. It tries valid backups on reopen and preserves unreadable files for inspection. Named checkpoints are separate. After recovery save a new design immediately. Restoring an older draft can require relinking project assets.

Open **Settings → Diagnostics and linked assets** to check dependencies, inspect memory, reassign missing materials, sounds and prefabs or copy a report. A shared JSON file cannot carry those Unity references. If scripts cannot compile, install the matching dependencies with Package Manager before opening Studio. Use **Tools → Tilekin → Diagnostics** only in a test project. Those checks create assets.

Review the copied report before attaching it to a public issue. Include steps, expected and observed results and a small example you can share. Do not include project secrets. The public guide and support tracker are at https://github.com/Jaryn2/Tilekin-Guide.
