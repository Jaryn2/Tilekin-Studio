# Tilekin Studio handbook

Open **Tools → Tilekin → User Guide** for the [illustrated tutorial](StartHere.html).

## Choose a workspace

Open **Advanced → Tools** to inspect generated tiles, edit a loop or test a map. On narrow tabs choose **More**. [Walk through the nine Studio tools and workflows](StudioTools.md)

Open **Tools → Tilekin → Studio**. Choose either card to resume that workspace. To bring an existing Classic set across, use **Continue in Advanced** inside Classic.

| I want to… | Choose | First step |
| --- | --- | --- |
| Make a map quickly | **Classic** | Pick Clover Cay, paint across the water and right-drag to erase. |
| Build platforms or customize layers | **Advanced** | Try Platform → Wall → Bricks and change the wall color. |
| Draw or import a source | **One tile** | Match your source size, pick a terrain and choose Draw a tile or Import PNG. |
| Edit a Studio draft in steps | **Guided** | Change the edges and switch back to Advanced to see the same design. |
| Reopen a project asset | **Open design** | Choose a Classic or Studio design saved inside this project. |

### Try the included examples

In Package Manager, select Tilekin, open **Samples** and import **First terrain**. For an editable custom package use **Assets/Tilekin/Samples/FirstTerrain**. Open **Start.md** in the sample folder. **Source.png** is a 16 px fill, **Grassland.json** and **Star meadow design.json** are Studio designs, and **Woodcut.json** is a reusable style. Load designs from **Home → Open JSON** and styles from **Advanced → Style → Load style**.

### Paint straight from a Unity Tile Palette

1. In Classic or Advanced, select **Sheet** to preview the export. Use **Hollow** to see outer edges, inner corners and the isolated tile together. The small loop and cross show paths. Junctions sit below them and the ten fills are on the far right. Choose **Compact** for the original 8 × 8 order.
2. Click **Add to Tile Palette** below the preview, or use **Guided → Export**. Choose **Create new palette** or **Append to** an existing writable palette in Assets with the same grid layout.
3. In Unity's **Tile Palette**, pick the top-left brush to connect edges while painting. Pick a piece below the blank row to paint that exact shape. Fixed pieces keep their animation and do not adapt to neighbors.
4. Select a scene Tilemap as the active target and paint. Appended sets go below the existing tiles. Zoom out if they are outside the current view.

Tilekin saves the supporting assets under **Assets/Tilekin Exports**. Keep that folder with your palette. **Build Unity set** lets you choose your own output folder and creates a fresh palette. **Save PNG** writes the sprite sheet alone.

### Rule Tile settings

Rule Tiles are on by default. Open **Advanced → Build**, **Workshop → Export**, **Guided → Export** or **Classic → Texture & Output**. Click **Rule Tiles on** to turn them off. The **Add to Tile Palette** menu also has an **Include Rule Tile** checkbox. The choice is saved with the design.

With rules on, paint the **third cell in the top row** of the generated palette. A matching neighbor is another copy of this same Rule Tile. The first cell is the regular connected Brush. Paint each connected area with one type. Turning rules off leaves the third cell empty and keeps the Brush, fixed pieces and any animation shortcut.

### Explore Workshop

Press **Cmd+F** on Mac or **Ctrl+F** on Windows in Advanced to focus **Search Workshop**. Type `water`, select **Ripples** with the arrow keys and press **Enter**. The result opens Environment and highlights the setting. **Esc** clears the search. To try a platform slope, search for `slope` and open **Rise %**. When a setting needs another option first, Tilekin gives you a hint. Searching never enables the option for you.

The layout button beside search lets you choose **Automatic**, **Sidebar**, **Categories** or **Compact**. Automatic uses a sidebar in wide tabs, two rows of categories in medium tabs and a page menu with arrows in small tabs. Tilekin remembers your preference and uses a smaller layout when space runs out. Select **Editor** to return to your previous tab.

Click a section heading to fold it. Use **Starting sets** above the map to reveal the terrain and preset choices. Very short tabs hide the comparison automatically. Make the tab taller to see it again.

| Group | Pages |
| --- | --- |
| Terrain | Materials, Shape, Transitions |
| Artwork | Pixels, Color, Details |
| World | Variations, Animation, Environment |
| Project | Physics, Library, Export |

Hover over a setting to compare the two tiles above the controls. Click its little picture to **pin** the comparison while you adjust other settings. Click **Unpin** to follow the pointer again. **Hide tips** makes more room in a small tab.

In **Advanced**, choose **Workshop** beside **Editor**. On narrow windows, open **Customize** first. In Classic, choose **Continue in Advanced** to keep the current set. For a quick trial, open **Transitions → Coastal starter → Build transition palette**, then paint grass, soil and water on one rectangular Tilemap.

Use **Pixels** inside Workshop for linked edges and corners. **Variations** sets fill odds and spacing. **Library** compares earlier versions. **Export → Refresh painted artwork → Check match** checks whether you can refresh existing artwork without replacing tile references.

[Workshop walkthrough and 80 additional features](Workshop.md)

### Paint animated tiles

1. Try **Classic → Clover Cay**. Leave **Animation on** and **Random starts** enabled. Choose **Add to Tile Palette → Create new palette**.
2. In Unity's Tile Palette, select the second cell in the top row (Base) and paint a patch of water on your scene Tilemap. The fourth slot is a shortcut to a single moving piece when the design has visible motion. The first slot connects terrain. You can also paint individual shapes below the gap.
3. Watch the water move in Scene view and in Play Mode. No Animator, extra script or animation clip is needed. An unchanged grass fill stays still even when its shoreline moves.

**Speed variation ±%** gives each grid cell a steady speed within a range. Try **8%** for water or foliage. At 5 FPS, that gives 4.6 to 5.4 FPS at the default Tilemap rate. The slider runs from 0 to 20%. It starts at 0% so existing designs keep their timing. The design seed and cell position determine the speed. Repainting or reopening the same scene keeps it stable.

In **Classic**, scroll to the bottom of the controls below **Random starts**. In **Advanced**, open **Motion**. In **Guided**, open **Export**. Choose a design with at least two frames. Check **Map** for the effect, then use **Add to Tile Palette** to export the new rates. A new export leaves older assets and painted scenes in place.

**Random starts** chooses where each tile begins in the loop. The two controls work independently. Enable both for a loose ripple, or turn off Random starts and set variation to 0% for a wave that stays together. Holds and ping-pong order are preserved. Sheet view and PNGs keep the authored frames in order.

**Tools → Tilekin → Preview animations in Scene** is on by default. Turn it off to pause editor previews without changing gameplay. If a tile stays still, check that the Tilemap's Animation Frame Rate is above zero and use a generated palette tile. A PNG contains the artwork alone.

**Upgrading from 4.9** — Existing connected brushes pick up the new timing automatically. Export a fresh palette for the moving shortcut and randomized starts on individual pieces and Rule Tiles. Existing scenes keep their asset references. Repaint older fixed or rule-based tiles with the new assets to use their randomized starts.

### Resize the Studio tab

Drag the edge of the window or a dock divider. In a wide tab the preview and controls sit side by side. Below 784 Unity UI points, use **Preview** and **Customize** to switch between them. For pixel editing choose **Customize → Pixels**, then **Pixel canvas**. Resizing keeps the design, map and scratch pixels intact.

In a short tab, click **Starting sets** to reveal the presets. In compact Advanced, use **More** for Classic and JSON files. Scroll within a panel for more controls. Resizing the tab only changes the preview. Use **Tile size** to change the export resolution.

### Continue a Classic set in Advanced

1. In **Classic**, click **Continue in Advanced** next to Home. Your map, title, colors, tile size, seed, animation and collider settings come across. The original remains editable in Classic.
2. In **Layers**, select **Base**, **Surface**, **Edge** or **Accent**. The four source layers keep their original order and 16 px logical grid at every export size. Their six swatches include your Classic color adjustments. Advanced sliders start at zero so you can add new adjustments. Use **+ Add** to layer on decorations, effects or artwork. In **Motion**, turn off **Classic only** to add an effect.
3. Choose **Save** to keep a permanent Studio design. To return to it later, open **Home → Resume Advanced**. Clicking **Continue in Advanced** again with the same unchanged Classic source resumes the current transferred draft.

Changing Classic after a transfer leaves your Advanced edits alone. Continuing from a changed source starts a fresh copy. Use **Home → Projects → History** to bring back a previous Advanced draft. Restoring one also archives the current draft. History lives in `UserSettings/Tilekin/History` on this computer. Save named assets for permanent copies.

### What gets saved

Classic and Advanced each have **one local draft per project**. Guided shares Advanced. Home shows both maps. Use Home to resume either draft. After the transfer, editing one copy leaves the other unchanged.

After a short pause in editing, when switching workspaces and on window close, Tilekin writes the drafts to `UserSettings/Tilekin/Workspace.json`. It keeps the previous checkpoint as `Workspace.json.bak`. Local drafts can disappear when cleaning project settings. Before changing a preset, opening another file or sharing a project, use **Save design** in Classic or **Save** in Advanced or Guided. These create independent assets. Use **Apply canvas** or **Save copy to design** before saving pixel work to an asset.

## Create a set from one tile

1. Open **Tools → Tilekin → Studio** and select **One tile**. Choose the pixel size, **Ground**, **Path**, **Platform** or **Isometric**, then an edge style.
2. Choose **Draw a tile** or **Import PNG**. You can also drop a square PNG or a sliced sprite from a PNG in Assets onto the example map. For a quick test, import the 16 px Source.png from First terrain with Ground and Grass selected.
3. **Source** updates the set as you draw. Try **Fill tile** first, pick a second color and draw details. Right-click to sample ink. Paint the map on the left, then click **Side**, **Outer** or **Inner** to inspect a connection.
4. **Edges** adjusts the border width, roughness and corner shape. **Color** adjusts the whole set and optional background. Click **Advanced** for layers, animation, patterns or individual pixel overrides. **Guided** returns to the same design.
5. **Export → Build Unity set** creates the connected brush, optional Rule Tile, palette, sample prefab, sprites and editable design. Use **Save** to keep an editable design without exporting. Save your draft before starting a different set.

## Choosing the source

Use a square, edge-to-edge material sample without a baked border. Tilekin samples the actual pixels and colors, clips exposed sides and shades the resulting outlines. Transparent holes and existing borders repeat. A single image cannot reveal artwork outside its bounds. Ordinary generation is local and deterministic.

Square source tiles can be up to 256 px. A larger PNG sheet can supply a sliced sprite. The chosen output size controls nearest-neighbor resampling. Select the original size to keep the fill pixel for pixel. Alpha below 128 is transparent. The 16 px example uses **Grass** and an Interior variation of 65. The first fill is the reference tile. Projection, grading, seam matching, style layers and overrides can modify the final pixels.

**Wrap** carries the brush across canvas boundaries. **Match seams** copies opposing border pixels in the generated material. It leaves the editable source intact. **Source inks** picks the nearest color from up to 256 original inks for edge shading. Flat single-color tiles need additional shades for a visible bevel. **Variation** changes nine additional interior slots using patches sampled from the source. The outermost pixels stay fixed. Plain, highly regular or tiny samples can yield identical fills. Leave Variation at zero to use only the first fill.

**Browse presets** filters by terrain type and searches biome or material names. **Source → Turn fill into source** flattens the current interior and keeps the scratch map. Use **Advanced → Pixels → Generate connected set from canvas** to start from an existing sketch. Both start a new design. Save the layered original first.

**Open design** loads a project asset and **Open file → Open JSON** reads a shared design. Share the design from **Export → Share editable JSON**. The next sections describe the Advanced workspace.

## Advanced workspace

Open **Tools → Tilekin → Studio** and click **Advanced** on Home or in Guided. The left side shows the starting sets and live preview. On the right, select a layer by name. Click one of its six swatches to edit a single shade, or choose a color below the library to recolor the layer. Adjust **Hue**, **Saturation** and **Darkness** while you paint.

### Make a platform

1. Click **Platform** at the top left to change the current layout. To start fresh, pick a **Starting sets** thumbnail. Save your draft first because a thumbnail replaces the layers.
2. Select **Paint → Ledges** for a sample map of floating platforms and cliffs. This replaces the preview map.
3. Click **Wall** on the right and try **Bricks**. A **+** on a shortcut adds the missing layer. Try **Top** for the walking surface, **Edge** for the rim, **Corners** for its shape and **Details** for decorations.
4. Under **Setup**, adjust **Elevation** to change the depth of the face. Use **Sheet** to inspect the resulting tiles. Choose **Save** to keep an editable design, **Save PNG** for the sheet or **Build Unity set** for a playable set.

## Advanced pattern drawing

1. Open **Tools → Tilekin → Studio** and choose **Advanced → Setup → New blank terrain**. The map and resolution stay in place. Set the Surface color in **Style → Patterns**. Enable Base for a second field of color or leave it hidden for transparency.
2. Choose **+ Draw pattern**. Pick an ink and drag in the grid. Right-drag erases. Edit the ink color to change every mark made with it. Switch between Paint, Sheet and Tile to check the results.
3. Try **Where → Border**, turn on **Follow edge**, and set Band width to 3. The first three rows of the pattern now run along the terrain edge. Use **North** for a grass fringe or **South** for a hanging border.
4. Choose **Contour → Cut → Drawn**. Drag across the profile to carve into exposed edges. Add one pixel of ink and two pixels of bevel, then move the light angle. Set **Finish → Recolor** to 100 and choose a dither to unify the colors.
5. **Save style** stores the reusable appearance. **Save** keeps the entire map and layer setup. **Build Unity set** exports the result.

## How styles work

**New blank terrain** replaces the design with two flat material layers. Undo restores the previous draft. The six **Looks** thumbnails change only the current style. They leave the underlying material stack, map, components, pixel overrides, timing and collision in place. Pick a sample and edit its pattern layers individually. Toggle **Apply style** off to see and export the underlying design. **Clear style** removes the style settings. Save custom work before switching samples.

**Setup → Keep style** carries both the style and painted map to a new terrain preset. This setting does not carry material layers. The **Style → Save style** file contains pattern layers, the contour profile, line, lighting, pixel size, six finish inks and dither. Load it from **Style → Load style**. The top bar's **Share JSON** and **Open JSON** work with complete designs. Final color grading, terrain corners and the world seed belong to the design.

### Patterns

Stack up to 32 patterns from bottom to top. Copy a layer, change its ink, offset it and try Multiply for a shadow or Screen for a highlight. Overlay, Darken and Lighten respond to the colors below. Cutout removes covered pixels. The generator applies patterns after material and motion passes, then adds contour ink, bevel, decorations and artwork. Finish runs before projection and individual cell overrides. The final grade and palette limit in Color also apply to overrides.

- **Painted** supports 4, 8, 16 and 32 pixel square grids with six independent inks and transparent cells. **Trace PNG** accepts a square PNG up to 256 px. You can also trace a saved component or the Pixels canvas. Tracing replaces the pattern using up to six frequent colors. Resizing resamples the drawing and adjusts repeats. Use Undo to recover lost detail.
- **Across** and **Down** set repeat counts per tile. At 16 px, an 8 px motif fits twice on each axis. For pixel-perfect motifs, match grid size times repeats to the tile resolution and switch off Seamless if its opposite-border copy alters the last row or column.
- **Procedural** layers include flecks, pebbles, waves, scales, weave, diamonds, stripes, patches, bricks and hatching. Use coverage, width, warp, stagger, mirror, seed and quarter turns to vary them. Higher coverage fills more repeat cells. Warp bends the coordinates. Some controls depend on the pattern.
- **Where** separates the surface, interior, border, individual sides, background or entire tile. Border distance starts at the exposed edge. A background pattern can generate a separate base brush even on a transparent starting design. For a scrolling pattern, enable Motion and adjust Travel X or Y in pixels per loop.
- **Contour** cuts into exposed edges. The 16-column profile repeats along each side. Corners and the underlying edge layers can also affect the result. Collision polygons are independent of the drawn silhouette.
- **Finish** groups pixels into blocks and maps brightness to a six-color ramp. Recolor blends the original colors with those inks. Dither affects this remap, so raise Recolor above zero to see it. Set a small block size to retain thin lines. Per-cell overrides from Pixels still take priority.

**Build → Use style** applies the current style to all starters or to the terrain sets of a biome kit. Isolated props retain transparency. Seed variations include the full current design. Selected assets keep their own styles.

## Build a landscape

Use **Paint** on the left to edit a 12 × 9 scratch map using the same lookup as the runtime brush. The right panel edits the design. Opening a preset replaces the draft unless you preserve the style and map. Save a copy before closing Unity. Double-click a Studio Design to reopen it. The editor makes a working copy and creates a fresh folder on every build, so earlier exports keep their references.

Each of 26 biomes has four starting sets. Heartland uses a connected foreground over a base. Crossing builds roads. Cliffs uses exposed platform sides. Sanctum projects a diamond onto a Unity isometric grid. Choose **Ground**, **Path**, **Platform** or **Isometric**, then click a **Starting sets** thumbnail. Use **Looks** to apply a style to the current terrain. The eight **Templates** offer separate starting recipes for countryside, platforms, dungeons, isometric terrain, farming, sci-fi, streets and interiors.

A design has one foreground-to-base pairing. To make a snowy bank, select Snow for Surface and Grass for Base. For a sandy shore, use Water over Sand and select Foam for Edge. Turn Base off to reveal another Tilemap. For more than two materials, stack transparent brushes on separate Tilemaps and set sorting orders. Two different brush assets do not automatically learn a transition between them. Paint each connected region with the same brush.

For a multi-level environment, choose Build → Biome kit → Unity assets → Build batch. The kit creates 37 designs, a shared palette and a 32 × 18 sample world on four Tilemaps. It includes 12 grass, 8 soil and 6 stone variants, animated water, a connecting path, moss cliffs, three trees, two bushes, flowers, mushrooms and fern. The upper terrace uses its own vertical offset and collider. The kit uses the chosen biome and tile resolution. Use Seed variations to batch the current edits instead.

## Layers

Read the stack from top to bottom as draw order. Base is outside the terrain mask. Surface and texture fill the inside. The first visible Corners layer controls the silhouette and the first visible Texture layer also controls material geometry. Lighting, outline, wall, edge and overlay passes run in stack order. Decorations and artwork composite last in their relative order. Artwork overrides in Pixels come after projection.

- Lock protects a layer from rolling. Lock on roll in Color keeps its ramp when randomizing other properties. Visibility, duplication and reordering are in Layers. **Setup → New seed** changes the world seed and placement pattern. A locked layer can still look different when another layer or global lighting changes.
- Materials and decorations have a searchable browser. The name field below it gives direct access to every variant. Change a material to clear its imported pixel source. A square PNG up to 256 × 256 can replace a surface or base. Alpha below 128 becomes transparent. Other pixels are opaque. Opacity over empty space uses deterministic dithering.
- Texture controls include density, grain, noise scale, cluster size, blades, stone rounding, brick and mortar geometry, cracks, weathering and smoothing. Controls affect relevant materials. Seamless mode chooses compatible periods and matches opposite borders of generated square fill tiles. Painted overrides can break a seam. Use Wrap in Pixels to draw across it.
- Corners adjusts radius, sharpness, erosion and blend width. Choose Solid, Dither, Waves, Dissolve, Stairs or Custom. The blue channel of a custom square PNG controls local inset. Edge controls the visible rim. Wall creates the face below the top. Elevation changes its depth, which also changes the top height in isometric projection.
- Add separate Shadow and Highlight layers with their own direction, strength, thickness and softness. Outline offers a second line along the wall. Stack moss, frost, puddles, corruption, blood, lichen, dust or scorch marks.
- Each Decoration layer gets an independent probability per generated variant. Count is an upper bound. Spacing is checked between instances in that layer and placement may leave fewer spots. Duplicate layers to mix props. Large stamps may clip at tile boundaries. Densities describe the generated library, so a small map may differ from the percentage. Random interiors are deterministic by coordinate.

## Color, custom artwork and time

A layer has six editable stops. Stop four anchors automatic light and shadow generation. Hue, brightness, saturation, contrast and temperature can operate on a layer or the whole set. Whole set also adds Darkness and the optional output color limit. Set the limit to zero to turn it off. Whole-set palettes enforce nearest-color matching. The workbench combines global and seasonal grades after local ones.

Sample PNG reads the most common opaque colors, orders them by luminance and fills six stops or up to 32 global slots. Load JSON and Save JSON exchange RGB integer lists. Share JSON includes settings, frame overrides, the map and embedded component pixels. PhysicsMaterial2D references are project-local and must be reassigned after JSON transfer.

In Pixels, pick a cell and frame, then choose Load chosen tile into canvas. Work on a copy before whole-set grading. Pencil, eraser, flood fill, color replacement, eyedropper, selection, movement, stamping, mirror axes, wrap, rotation, flips and undo/redo are provided. Select a rectangle, switch to Move, and drag it. Right-click to sample. The scratch canvas has its own size. Applying a different-sized image uses nearest-neighbor sampling.

Save copy to design stores a bitmap as a reusable component. Stamp paints it at the current brush size. Add as layer repeats it over foreground tiles. Apply canvas replaces one output cell for the indicated frame or every frame. Choose another frame and apply again to copy it. Clear override restores the generated output. Save or apply a scratch canvas before leaving it. Only applied edits and saved components travel with a design.

Motion groups 14 effect families into three intensities. Pick 1–16 frames, 1–16 ticks per second and 1–8 ticks per frame. Playback loops or reverses without duplicating the endpoints. Direction steers flowing textures. Wind moves stamped foliage and grass, and foam tracks boundaries. Some effects require a relevant material or edge. The PNG stores each authored frame once. Unity stores the playback order, including held and reversed frames.

## Unity assets and runtime

The standard sizes are 8, 16, 24, 32, 48 and 64 logical pixels. The procedural renderer works at the selected resolution. Indexed prop silhouettes and imported bitmaps are resampled. PPU zero uses the resolution. The sample grid scales to tile size divided by PPU. Use a pixel-aligned camera with uncompressed point-filtered sprites. At the largest setting a full 16-frame Hollow sheet is 1280 × 8192 with up to 1,024 sprites. Large sets can be slow to import or regenerate on the main thread.

Hollow uses 20 columns and eight rows per frame. Compact uses eight columns and eight rows. Frames stack vertically. Logical IDs follow the Compact order, counted from the top left. Use SheetLayout.Hollow.Column(id) and Row(id) for the physical sprite location. Slots 0–45 are exposed masks. Slots 46–55 are ten interiors. Slots 56–63 contain the base and remain unsliced with Base off. Eight input bits run clockwise from north. Diagonal bits count only where both adjacent sides touch. The result is 47 canonical masks for all 256 inputs. The isometric grid uses a 2:1 diamond within a square sprite. Its map preview supports painting without the rectangular grid overlay.

The connected brush supports animation and position-based fill variation together. The optional Rule Tile supports custom neighbor tests, fixed or random interiors and per-rule animation and collider settings. The Animation shortcut plays a visibly changing fill, base or edge without adjacency rules. Keep Tilekin and Tilemap Extras installed for these assets. Pick one type of brush per connected region.

Collision can be None, Grid or a custom polygon. Enter a simple perimeter with 3–16 vertices in normalized coordinates, starting at the bottom left. Shape presets include a diamond, a platform and a box. This default is shared across foreground cells. Workshop → Physics can override it per shape or trace individual silhouettes. PhysicsMaterial2D belongs to the sample TilemapCollider2D. For differing physical materials use separate Tilemaps. Movement and footstep settings are metadata for your own player controller or sound library.

The generated single-set Sample includes SeasonPlayer. In Play mode change season and light phase or enable automatic cycling. Each change rebuilds temporary textures and swaps brush references without editing disk assets. The combined biome example uses fixed exported brushes. Game code can query the sample at the player's feet and update lighting.

```csharp
using Tilekin;
using UnityEngine;

public sealed class WeatherExample : MonoBehaviour
{
    public SeasonPlayer world;
    public Transform feet;

    void Start()
    {
        world.Apply(Season.Autumn, LightPhase.Dusk);
        TerrainBrush tile = world.At(feet.position);
        if (tile) Debug.Log(tile.footstep + " x" + tile.movement);
    }
}
```

Use Library.Preset(index) or Library.Kit(biome,index) for code-driven generation. Create a new Loom with the Blueprint after each change, then call Sheet(frame) or Tile(cell,frame). Output is row-major RGB integers, top left first, with −1 for transparency. Reference Tilekin.Runtime from your assembly definition. Leave Tilekin installed for live connected brushes and runtime regeneration. Standalone PNGs are independent.

## Checks and recovery

If types from RuleTile or AnimatedTile are missing, install 2D Tilemap Extras. For Sprite Editor provider errors, check 2D Sprite. If your Palette window was open during a build, reopen it. A custom texture postprocessor may override the generated sprite settings. Run Tools → Tilekin → Diagnostics → Verify Studio export to locate importer issues. In batch mode use the execute method Tilekin.Editor.StudioVerification.Verify.

For a final Play mode check, place the new sample near the camera, animate the water, change season and lighting, and paint a connected patch. Inspect the Tilemap Collider 2D outlines and check corners after erasing the middle. Repeat with an isometric and a transparent platform design in the render pipeline you plan to ship.

The implementation uses Unity's [Sprite Editor data providers](https://docs.unity3d.com/Packages/com.unity.2d.sprite@1.0/manual/DataProvider.html) and [Tilemap Extras rules](https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@6.0/api/UnityEngine.RuleTile.TilingRule.html). The modular editing concept was inspired by [Pixel Hero Maker](https://assetstore.unity.com/packages/2d/characters/pixel-hero-maker-250116). This release contains original code and procedurally rendered art.
