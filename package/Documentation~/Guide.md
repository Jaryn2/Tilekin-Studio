# Tilekin Studio handbook

## Build a landscape

The left panel selects a starting point. The center paints a 12 × 9 scratch map using the same lookup as the runtime brush. The right panel edits the design. Opening a preset replaces the draft. Save a copy before closing Unity. Double-click a Studio Design to reopen it. The editor makes a working copy and creates a fresh folder on every build, so earlier exports keep their references.

Each of 26 biomes has four starting sets. Heartland uses a connected foreground over a base. Crossing builds roads. Cliffs uses exposed platform sides. Sanctum projects a diamond onto a Unity isometric grid. Choose a family and press Load preset, or click a biome thumbnail. The eight style buttons offer separate starting recipes for countryside, platforms, dungeons, isometric terrain, farming, sci-fi, streets and interiors.

A design has one foreground-to-base pairing. To make a snowy bank, select Snow for Surface and Grass for Base. For a sandy shore, use Water over Sand and select Foam for Edge. Turn Base off to reveal another Tilemap. For more than two materials, stack transparent brushes on separate Tilemaps and set sorting orders. Two different brush assets do not automatically learn a transition between them. Paint each connected region with the same brush.

For a multi-level environment, choose Build → Biome kit → Unity assets → Build batch. The kit creates 37 designs, a shared palette and a 32 × 18 sample world on four Tilemaps. It includes 12 grass, 8 soil and 6 stone variants, animated water, a connecting path, moss cliffs, three trees, two bushes, flowers, mushrooms and fern. The upper terrace uses its own vertical offset and collider. The kit uses the chosen biome and tile resolution. Use Seed variations to batch the current edits instead.

## Layers

Read the stack from top to bottom as draw order. Base is outside the terrain mask. Surface and texture fill the inside. The first visible Corners layer controls the silhouette and the first visible Texture layer also controls material geometry. Lighting, outline, wall, edge and overlay passes run in stack order. Decorations and artwork composite last in their relative order. Artwork overrides in Pixels come after projection.

- Lock protects a layer from rolling. Lock on roll in Color keeps its ramp when randomizing other properties. Visibility, duplication and reordering are in Layers. Reroll changes the world seed and placement pattern. A locked layer can still look different when another layer or global lighting changes.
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

The standard sizes are 8, 16, 24, 32, 48 and 64 logical pixels. The procedural renderer works at the selected resolution. Indexed prop silhouettes and imported bitmaps are resampled. PPU zero uses the resolution. The sample grid scales to tile size divided by PPU. Use a pixel-aligned camera with uncompressed point-filtered sprites. At the largest setting a full 16-frame sheet is 512 × 8192 with up to 1,024 sprites. Large sets can be slow to import or regenerate on the main thread.

Each frame is an 8 × 8 grid counted from the top left. Frames stack vertically. Slots 0–45 are exposed masks. Slots 46–55 are ten interiors. Slots 56–63 contain the base and remain unsliced with Base off. Eight input bits run clockwise from north. Diagonal bits count only where both adjacent sides touch. The result is 47 canonical masks for all 256 inputs. The isometric grid uses a 2:1 diamond within a square sprite. Its map preview supports painting without the rectangular grid overlay.

The connected brush supports animation and position-based fill variation together. The native Rule Tile uses random interiors on static output and the first interior sequence for animated output. The Animated Tile asset plays that sequence without adjacency rules. Pick one type of brush per connected region.

Collision can be None, Grid or a custom polygon. Enter a simple perimeter with 3–16 vertices in normalized coordinates, starting at the bottom left. Shape presets include a diamond, a platform and a box. The physics shape is shared across foreground cells, including corners. PhysicsMaterial2D belongs to the sample TilemapCollider2D. For differing physical materials use separate Tilemaps. Movement and footstep settings are metadata for your own player controller or sound library.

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

If types from RuleTile or AnimatedTile are missing, install 2D Tilemap Extras. For Sprite Editor provider errors, check 2D Sprite. If your Palette window was open during a build, reopen it. A custom texture postprocessor may override the generated sprite settings. Run Tools → Tilekin → Verify Studio export to locate importer issues. In batch mode use the execute method Tilekin.Editor.StudioVerification.Verify.

For a final Play mode check, place the new sample near the camera, animate the water, change season and lighting, and paint a connected patch. Inspect the Tilemap Collider 2D outlines and check corners after erasing the middle. Repeat with an isometric and a transparent platform design in the render pipeline you plan to ship.

The implementation uses Unity's [Sprite Editor data providers](https://docs.unity3d.com/Packages/com.unity.2d.sprite@1.0/manual/DataProvider.html) and [Tilemap Extras rules](https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@3.1/api/UnityEngine.RuleTile.TilingRule.html). The modular editing concept was inspired by [Pixel Hero Maker](https://assetstore.unity.com/packages/2d/characters/pixel-hero-maker-250116). This release contains original code and procedurally rendered art.
