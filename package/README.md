# Tilekin Studio 4.1.0 for Unity 6000.3

Open **Tools → Tilekin → Studio** after the package finishes compiling.

## Install one format

For a new installation use **Package Manager**. Keep **com.tilekin.pixel-tileset-maker-4.1.0-6000.3.tgz** in a permanent location. Open Window → Package Management → Package Manager, use the + menu, select **Install package from tarball** and choose this .tgz file. Unity resolves the manifest dependencies including 2D Sprite, 2D Tilemap Editor and 2D Tilemap Extras 6.0.3.

If you prefer editable source under Assets/Tilekin, install **2D Sprite**, **2D Tilemap Editor** and **2D Tilemap Extras 6.0.3** through Package Manager first. Then choose Assets → Import Package → Custom Package and import **Tilekin-4.1.0-6000.3.unitypackage**. Installing both formats duplicates assemblies.

## Update an existing project

Use the same installation format as the old version. For a tarball, select the matching new tarball in Package Manager. For an existing Assets/Tilekin folder, back up local code changes, update Tilemap Extras and reimport the custom package. When upgrading the Editor from 6000.3 to 6000.7, select the 6000.7 distribution. Keep existing Design assets, exported PNGs, Tilemaps and prefabs. The script asset identifiers and serialized design fields are unchanged. Original Tilekin designs open with Tools → Tilekin → Classic Maker.

## Check the installation

Run **Tools → Tilekin → Verify Studio export**. It creates a new sample folder inside Assets and checks slicing, rules, animation timing, collision data, brush updates and prefabs. For an interactive check, double-click its Design, drag the Sample prefab into a scene, then enter Play mode. In the sample's Season Player component, switch from Summer to Winter and check the water animation.

## First five minutes

1. Open **Tools → Tilekin → Studio**. Maximize the window or use the scrollbars. Select Clover Coast on the left and choose Heartland.
2. Paint land with the left button. Shift-drag or right-drag to remove it. Switch to Sheet and click a sprite to inspect it.
3. Choose Surface in Layers and search for Grass. In Color, change the fourth swatch, press **Shade from midtone** and lock its color. Switch to Whole set for overall darkness.
4. Add a Decoration layer, search for Pine and try Single. Adjust frequency and size. Use Motion to preview the animation. Save design makes a project asset. Share JSON makes a portable copy.
5. Choose **Build Unity set** and pick a parent folder inside Assets. Drag the generated Sample prefab into the scene. Open Window → 2D → Tile Palette and choose the set's Palette. Its first cell is the terrain brush. Use the second cell for the base, third for the native Rule Tile, and fourth for a standalone animated interior when present.
6. Choose **Tools → Tilekin → Verify Studio export** to create a test set and check the live importer, collision, brush updates, rules and prefabs. This leaves a usable example under Assets.

See the [Studio handbook](Documentation~/Guide.md), [feature checks](Documentation~/Feature-Audit.md) and [Classic guide](Documentation~/Classic.md).
