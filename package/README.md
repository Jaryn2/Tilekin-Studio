# Tilekin Studio 4.2.0 for Unity 6000.3

Open **Tools → Tilekin → Studio** after the package finishes compiling.

## Install one format

For a new installation use **Package Manager**. Keep **com.tilekin.pixel-tileset-maker-4.2.0-6000.3.tgz** in a permanent location. Open Window → Package Management → Package Manager, use the + menu, select **Install package from tarball** and choose this .tgz file. Unity resolves the manifest dependencies including 2D Sprite, 2D Tilemap Editor and 2D Tilemap Extras 6.0.3.

If you prefer editable source under Assets/Tilekin, install **2D Sprite**, **2D Tilemap Editor** and **2D Tilemap Extras 6.0.3** through Package Manager first. Then choose Assets → Import Package → Custom Package and import **Tilekin-4.2.0-6000.3.unitypackage**. Installing both formats duplicates assemblies.

## Update an existing project

Use the same installation format as the old version. For a tarball, select the matching new tarball in Package Manager. For an existing Assets/Tilekin folder, back up local code changes, update Tilemap Extras and reimport the custom package. When upgrading the Editor from 6000.3 to 6000.7, select the 6000.7 distribution. Keep existing Design assets, exported PNGs, Tilemaps and prefabs. Existing script identifiers are preserved. New style fields are additive. Original Tilekin designs open with Tools → Tilekin → Classic Maker.

## Check the installation

Run **Tools → Tilekin → Verify Studio export**. It creates a new sample folder inside Assets and checks slicing, rules, animation timing, collision data, brush updates and prefabs. For an interactive check, double-click its Design, drag the Sample prefab into a scene, then enter Play mode. In the sample's Season Player component, switch from Summer to Winter and check the water animation.

## Draw a tileset from scratch

1. Open **Tools → Tilekin → Studio** and choose **New blank terrain**. The map and resolution stay in place. Set the Surface color in **Style → Patterns**. Enable Base for a second field of color or leave it hidden for transparency.
2. Choose **+ Draw pattern**. Pick an ink and drag in the grid. Right-drag erases. Edit the ink color to change every mark made with it. Switch between Map, Sheet and Tile to check the results.
3. Try **Where → Border**, turn on **Follow edge**, and set Band width to 3. The first three rows of the pattern now run along the terrain edge. Use **North** for a grass fringe or **South** for a hanging border.
4. Choose **Contour → Cut → Drawn**. Drag across the profile to carve into exposed edges. Add one pixel of ink and two pixels of bevel, then move the light angle. Set **Finish → Recolor** to 100 and choose a dither to unify the colors.
5. **Save style** stores the reusable appearance. **Save design** keeps the entire map and layer setup. **Build Unity set** exports the result.

## Try a biome

1. Open **Tools → Tilekin → Studio**. Maximize the window or use the scrollbars. Select Clover Coast on the left and choose Heartland.
2. Paint land with the left button. Shift-drag or right-drag to remove it. Switch to Sheet and click a sprite to inspect it.
3. Choose Surface in Layers and search for Grass. In Color, change the fourth swatch, press **Shade from midtone** and lock its color. Switch to Whole set for overall darkness.
4. Add a Decoration layer, search for Pine and try Single. Adjust frequency and size. Use Motion to preview the animation. Save design makes a project asset. Share JSON makes a portable copy.
5. Choose **Build Unity set** and pick a parent folder inside Assets. Drag the generated Sample prefab into the scene. Open Window → 2D → Tile Palette and choose the set's Palette. Its first cell is the terrain brush. Use the second cell for the base, third for the native Rule Tile, and fourth for a standalone animated interior when present.
6. Choose **Tools → Tilekin → Verify Studio export** to create a test set and check the live importer, collision, brush updates, rules and prefabs. This leaves a usable example under Assets.

See the [Studio handbook](Documentation~/Guide.md), [feature checks](Documentation~/Feature-Audit.md) and [Classic guide](Documentation~/Classic.md).
