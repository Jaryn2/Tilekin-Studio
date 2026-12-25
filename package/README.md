# Tilekin Studio 4

A Unity editor for generating, drawing, testing and exporting pixel terrain. Open **Tools → Tilekin → Studio**. All of the artwork comes from the included code and indexed motifs.

## Install one format

Target editor: Unity 2022.3 LTS. Use a 2D project. Close a running game before editing assets.

**Package Manager** is the simplest route. Keep the .tgz in a permanent location. In Window → Package Manager, click + and choose Add package from tarball. Select com.tilekin.pixel-tileset-maker-4.0.0.tgz. Its manifest declares 2D Sprite, 2D Tilemap Editor and 2D Tilemap Extras 3.1.3.

**Custom Package** puts editable sources under Assets/Tilekin. Install 2D Sprite, 2D Tilemap Editor and 2D Tilemap Extras 3.1.3 through Package Manager first, then use Assets → Import Package → Custom Package. Import the whole .unitypackage. Do not install both formats.

**Upgrading**. Back up the project, keep the same installation method and replace the previous package. Existing designs open with Tools → Tilekin → Classic Maker. Classic and Studio designs have different data formats. Save a new Studio design to start using the new tools. The Studio component importer accepts square PNGs from either workflow.

## First five minutes

1. Open **Tools → Tilekin → Studio**. Maximize the window or use the scrollbars. Select Clover Coast on the left and choose Heartland.
2. Paint land with the left button. Shift-drag or right-drag to remove it. Switch to Sheet and click a sprite to inspect it.
3. Choose Surface in Layers and search for Grass. In Color, change the fourth swatch, press **Shade from midtone** and lock its color. Switch to Whole set for overall darkness.
4. Add a Decoration layer, search for Pine and try Single. Adjust frequency and size. Use Motion to preview the animation. Save design makes a project asset. Share JSON makes a portable copy.
5. Choose **Build Unity set** and pick a parent folder inside Assets. Drag the generated Sample prefab into the scene. Open Window → 2D → Tile Palette and choose the set's Palette. Its first cell is the terrain brush. Use the second cell for the base, third for the native Rule Tile, and fourth for a standalone animated interior when present.
6. Choose **Tools → Tilekin → Verify Studio export** to create a test set and check the live importer, collision, brush updates, rules and prefabs. This leaves a usable example under Assets.

See the [Studio handbook](Documentation~/Guide.md), [feature checks](Documentation~/Feature-Audit.md) and [Classic guide](Documentation~/Classic.md).
