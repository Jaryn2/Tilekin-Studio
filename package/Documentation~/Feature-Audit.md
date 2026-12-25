# Tilekin 4.1 compatibility checks for Unity 6000.3

The editor and runtime C# sources were compiled externally against the Unity 6000.3.31f1 API assemblies and the 2D Sprite and Tilemap Extras 6.0.3 APIs used by Tilekin. A separate player compilation checks that the runtime works without UnityEditor references. The compiled Studio and Classic asset-opening callbacks match the signatures accepted by this Editor. The generator and serialized data model remain unchanged. The generator tests run outside Unity with .NET 8.

**Live Unity verification is pending.** The build machine has no Unity Editor installed. These checks do not run Unity's package resolver, import pipeline, window events, scene rendering, physics or Play mode. Tools → Tilekin → Verify Studio export provides project-side checks. The browser tests below apply to the unchanged standalone preview.

[Unity 6000.3 Tilemap Extras](https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.2d.tilemap.extras.html) · [Tarball installation](https://docs.unity3d.com/6000.3/Documentation/Manual/upm-ui-tarball.html)

## Checklist

“Tested” identifies generator or browser coverage. “Compiled” identifies source present in the Unity build with hands-on verification outstanding. The tests do not exhaustively exercise every slider, material combination or animation on a device.

| Requested capability | Where to find it | Evidence |
| --- | --- | --- |
| Redesigned modular editor, switching presets, live tile, sheet and painted map | Studio, Library and Preview panels | Compiled. All presets rendered. Offline painting tested |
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
| Native Rule Tile, Animated Tile, automatic slicing, Tile Palette and Sample prefab | Build Unity set | Compiled with Unity dependencies. Live verification command supplied |
| Physics material, custom collision, movement factor and footstep category | Build and SeasonPlayer.At | Compiled. Game controller consumes the metadata |
| Randomized painting, runtime generation, season and day/night changes | TerrainBrush, Loom and SeasonPlayer | 16 season/light combinations rendered. Play mode pending |
| Batch export of kits, variations, all starters or selected assets | Build → Batch builder | Generator and example bundles tested. Native folder actions compiled |
| 8, 16, 24, 32, 48, 64 px native output and PPU override | Workspace and Build | Every resolution tested. PPU import pending |
| Sharing designs and libraries | Save design, Share JSON, Open JSON, component list | 37 shared designs deserialized and reproduced their source frame exactly |
| Additional tools | Searchable thumbnails, portable art pack, world prefab, independent playground, sample verifier | Browser and generated assets tested. Prefab verification pending |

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

These totals count procedural variants. The 3,389 Studio assertions include renderer output, masks, palette and grade checks, input validation, pixel operations, animation order, JSON content and biome coverage. Classic also passed its 384 configuration regression matrix. The offline preview uses 16 px generated sheets with whole-set color adjustment. The complete editor lives inside Unity.
