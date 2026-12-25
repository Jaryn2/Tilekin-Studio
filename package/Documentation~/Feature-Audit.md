# Tilekin 8.0 beta compatibility checks for Unity 6000.3

[Studio 8 beta](Studio8.md) includes 1,638 new generator checks. TourCheck and FastPlayCheck target disposable projects only. Recovery tests intentionally damage their own temporary checkpoint. macOS checks include both Unity versions, and Unity 6.7 also used URP 2D. Windows Editor verification remains open.

[Studio tools walkthrough](StudioTools.md)

The 7.0 checks add 2,654 assertions for editing, frame mapping, blending, rule patterns and test grids. In a disposable Unity project, qa/StudioToolsCheck.cs exercises multi-frame locks, duplicated frames, variations, saved checkpoints, GIF output, rule coverage, palette creation and re-export backups. Three GIFs decoded independently at 8, 16 and 64 pixels. The Editor walkthrough included click-to-edit, drawing, frame and layer dragging, hold changes, map painting and rule ordering. The seam hint compares opposing fill edges. The square layout sandbox helps inspect artwork and does not simulate Unity physics.

[Workshop guide and feature inventory](Workshop.md)

In Unity 6000.7, the **Search Workshop** tests in qa/WorkshopPreviews.cs check every illustrated setting and six aliases. The live window checks covered a 380 × 340 tab, a taller compact tab, grouped categories and a wide sidebar. Keyboard checks in the Mac editor covered Cmd+F, typing, arrow selection, Enter, Escape, the highlighted result and returning to the previous Editor tab.

The Rule Tile checks include 1,285 source assertions. In Unity 6000.7, qa/RuleTileCheck.cs paints every one of the 256 neighbor patterns for eight-neighbor, four-side and custom-only settings. It also checks Classic export, disabled exports, appending a palette, in-place updates, still and animated outputs, colliders and priority.

The Workshop preview check rendered 1,092 combinations across top-down, platformer and isometric designs in Unity 6000.7. Each run compared the design before and after to check for unintended edits. The editor test also exercised pinning, unpinning, slider changes, hiding and showing the help panel, scrolling and compact tabs.

2,450 Workshop assertions cover directional links, ink locks, layer masks, material blending, placement, seam repair, three-material joins, slopes, timing and motion masks. In Unity 6000.7 we exercised the twelve Workshop pages, the narrow inspector, saved brush and sprite IDs during an update, invalid update rejection, sheet extraction, a three-material junction, animated foam, one-way collision, contact animation, effects and breakable tiles. These checks do not exhaust every control combination.

Speed variation adds 1,031 checks for bounds, distribution, repeatability, transfer and preserving the selected speed at 0%. A live Unity 6000.7 test measured frame advances on 53 painted cells, including a shared-speed control row. Rates stayed stable across save, reload and Play Mode. Classic, Guided, Advanced and isometric previews each reused a single map texture during varied playback.

Motion tests include 889 generator checks and a Unity 6000.7 painting test. The test used 11 palette picks across Classic and Advanced, including a held and reversed sequence. It compared 21 identical water tiles with randomized starts against 21 synchronized tiles at double the normal Tilemap rate. Offsets matched in Scene view, after saving and reopening the scene, in Play Mode and after returning to edit mode. Preview frames left the saved scene clean.

Sheet checks include 1,474 assertions on both layouts, slot placement, orientation and blank cells. Unity 6000.7 checks cover direct palette creation and selection, appending below existing content, fixed animated pieces, reload, and preserving the original compact PNG.

Resize checks in Unity 6000.7 covered docked and floating Studio, switching between split and compact layouts, painting and erasing opposite corners after a resize, and retaining the Advanced scratch canvas.

The Editor and player assemblies compiled against the Unity 6000.3.31f1 API and Tilemap Extras 6.0.3. Both asset-open callbacks matched the Editor. The .NET generator suite includes 252 checks for style rendering, bypass, transfer, grid size, repeat, palette tracing, direction, custom borders, background output, blending and invalid inputs.

Live Unity 6.7 testing covered a clean Git install, automatic resolution of Tilemap Extras 10.0.2, Version Manager profile detection, 256 sprites, 47 rules, polygons, PPU, brush updates, prefabs, a styled design and seasonal swaps in Play Mode. Unity 6.3 also ran the ten scene checks and repeated Play Mode entries with domain reload disabled. Unity 6.7 automated window checks exercised all seven Advanced tabs, Platform and Wall selection, a Bricks material change, wall recoloring, compact navigation and returning to Guided. The standalone browser playground covers the original presets only.

[Unity 6000.3 Tilemap Extras](https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.2d.tilemap.extras.html) · [Tarball installation](https://docs.unity3d.com/6000.3/Documentation/Manual/upm-ui-tarball.html)

6,910 single-tile checks cover automatic edges, distinct corners, matching fills, palette constraints, variants, seams and connectivity. A PNG went through decoding, export and saved asset reload in Unity 6.7.

## Classic transfer

1,275 checks cover Classic transfers, including pixel comparisons across all 64 slots and every frame for 384 configurations. The Unity 6.7 window test transferred a 32 px map, added a layer, restored the previous Advanced draft with a scratch canvas and physics material, then restored the transfer and resumed it after restarting Unity.

## Workspace recovery

The Unity 6.7 test selected Classic from Home, painted, switched directly to Advanced, chose Bricks, edited a second map, switched back and checked the selected layer. Both maps, a scratch bitmap and a PhysicsMaterial2D reference survived closing the window and restarting the Editor. Home was checked at 1150 × 795 and 810 × 555.

## Checklist

“Tested” identifies generator or browser coverage. “Compiled” identifies source present in the Unity build with hands-on verification outstanding. The tests do not exhaustively exercise every slider, material combination or animation on a device.

| Requested capability | Where to find it | Evidence |
| --- | --- | --- |
| Blank terrain, hand-painted motifs, pattern masks, custom profiles, finish and style transfer | Style | 252 generator checks and custom export in Unity 6.7 |
| Redesigned modular editor, switching presets, live tile, sheet and painted map | Advanced left preview and right inspector | All presets rendered. Editor navigation tested at 1150 × 795 and 810 × 556 |
| Visibility, locking, independent layer colors, rolling, duplication, removal and ordering | Layers, Color and Shuffle | Lock and color-lock tested. UI compiled |
| Surface, texture, edges, corners, walls, highlights, shadows, outlines | Layers and Loom renderer | Native renderer tested for presets and edge variants. UI compiled |
| Light direction, thickness, intensity, shadow softness, opacity, internal outlines | Highlight, Shadow and Outline | Compiled and present in the rendering passes |
| Moss, frost, puddles, corruption, blood and more | Stack Overlay layers | Compiled. Moss used by the biome test |
| Editable shade stops, hue, saturation, brightness, darkness, contrast, temperature, global grade | Color | Renderer and browser color tests. Native pickers compiled |
| Automatic shadows and highlights, limited colors, palette locks | Shade from midtone, Max colors, Lock on roll | Color ceilings and locks tested |
| PNG color sampling, custom palettes, save, load and share | Color and Share JSON | 78 palette files validated. Unity PNG loader compiled |
| Top down, side view and isometric | Workspace projection, Sample Grid | All three rasterizations at six sizes tested. Live Grid pending |
| RPG, platform, dungeon, isometric, farming, sci-fi, urban, interior | Eight style starters | Each starter generated a sheet |
| Noise scale, density, grain, patterns, smoothness, clusters and grass height | Texture | Renderer compiled and exercised. Exact appearance varies with material |
| Stone shape and size, brick width, height, spacing, cracks, weathering and roughness | Texture and Edge | Renderer compiled and exercised |
| Random seed, seamless texture generation, varied interiors | Terrain and layer seeds | Repeatability, wrap borders and mask lookup tested |
| Multiple decorations with size, rotation, spacing, frequency, color, variation and placement | Add Decoration repeatedly | All 312 variants rendered distinctly in controlled 32 px samples |
| Pencil, eraser, bucket, replacement, eyedropper, selection, movement, mirrors, rotation, flips, wrapping, undo and redo | Pixels | Pixel operations tested. Native mouse and undo stack compiled |
| PNG import, custom brushes, saved components, artwork layers, custom transition masks | Pixels, Layers, Corners | Bitmap copy and JSON round-trip tested. Import UI compiled |
| Grass to sand, sand to water, snow to grass, soil to stone | Surface and Base pair | Per-pair renderer and 47 masks tested. Multiple terrain pairs use separate layers |
| Inner and outer corners, transition patterns and width, cliffs and roads | Corners, Edge, Wall, Road network | All masks and cardinal road exits tested |
| Adjustable height and multiple levels | Elevation, projected diamonds and raised biome terrace | 26 layouts rendered. Unity sorting and collision pending |
| Water, lava, waterfalls, rivers, wind, glow, foam and other motions | Motion | 42 distinct sequences rendered with relevant materials |
| Direction, amplitude, speed, frame count, per-frame holds, loop, ping-pong, frame painting | Motion and Pixels | Playback order and cel override tested. Runtime playback pending |
| Biome creation with grass, soil, stone, water, shore, cliffs, plants, trees and paths | Build → Biome kit | 26 × 37 recipes and 26 four-layer maps generated |
| Native Rule Tile, Animated Tile, automatic slicing, Tile Palette and Sample prefab | Build Unity set | 6.7 live export passed |
| Physics material, custom collision, movement factor and footstep category | Build and SeasonPlayer.At | Compiled. Game controller consumes the metadata |
| Randomized painting, runtime generation, season and day/night changes | TerrainBrush, Loom and SeasonPlayer | 16 season/light combinations rendered. Seasonal swap passed on 6.7 |
| Batch export of kits, variations, all starters or selected assets | Build → Batch builder | Generator and example bundles tested. Native folder actions compiled |
| 8, 16, 24, 32, 48, 64 px native output and PPU override | Workspace and Build | Every resolution tested. PPU import passed on 6.7 |
| Sharing designs and libraries | Save design, Share JSON, Open JSON, component list | 37 shared designs deserialized and reproduced their source frame exactly |
| Additional tools | Searchable thumbnails, portable art pack, world prefab, independent playground, sample verifier | Browser and generated assets tested. Sample prefab verified on 6.7 |

## Counts and interpretation

| Library | Construction | Result |
| --- | --- | --- |
| Materials | 26 texture families × 6 profiles | 156 |
| Edges | 10 borders × 6 treatments | 60 |
| Decorations | 52 original indexed silhouettes × 6 arrangements | 312 |
| Presets | 26 biomes × 4 configurations | 104 |
| Palette library | 26 source palettes × 3 grades | 78 |
| Animation library | 14 effects × 3 intensities | 42 |
| Perspectives | Top down, side view and isometric | 3 |

These totals count procedural variants. The 23,247 Studio assertions include renderer output, masks, palette and grade checks, input validation, pixel operations, animation order, JSON content and biome coverage. Classic also passed its 384 configuration regression matrix. The offline preview uses 16 px generated sheets with whole-set color adjustment. The complete editor lives inside Unity.
