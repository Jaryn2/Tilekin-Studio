# Tilekin Studio 8.1.0-rc.1 for Unity 6000.3

Open **Tools → Tilekin → Studio** after the package finishes compiling. Choose **Tools → Tilekin → User Guide**. The [illustrated handbook](Documentation~/StartHere.html) works offline.

**API release candidate** · [Start the Studio 8 walkthrough](Documentation~/Studio8.md) · [Get help and report bugs](https://github.com/Jaryn2/Tilekin-Guide)

Open **Tools → Tilekin → AI Workspace** for private previews, optional Codex requests and follow-up edits. Use **Tools → Tilekin → Integrations** for offline suggestions, optional MCP and local REST. [Read the developer guide](Documentation~/Integrations.md). This preview is separate from [8.0 RC1](https://github.com/Jaryn2/Tilekin-Studio/releases/tag/v8.0.0-rc.1).

**Getting started** · Choose **New project** on Home. In Advanced, find Variations, Style library, Quality check and Project safety under **Tools**. For fixed pieces without Tilekin scripts choose **Export assistant → Unity set → Unity Standard**.

Open **Advanced → Compare** to pin the current design and inspect edits. **Tools → Workshop** pairs setting examples and lists favorites and recent adjustments. Choose **Tools → Export assistant** to check files and create a Unity set, append to an existing palette, save a PNG or export for another engine.

Open **Tools → Tilekin → Tutorials** or choose **Tutorials** on Home. Choose from 24 interactive lessons. Try **Terrain → Explore the Workshop** or **Terrain → Make platformer tiles**, then use **Unity → Unity Tile Palette** to export your current Advanced design. Follow the highlight or press **Show me** to find the control again.

Use **Advanced → Tools → Examples** to explore ten worlds or **Map → Play this map** to try a layout. Press **Cmd+K** or **Ctrl+K** in Advanced to find commands. Back up your project first. The default Git URL follows the test build. Append `#stable` for the last stable build or `#v7.0.0` to pin the previous release.

## Choose a workspace

Open **Advanced → Tools** to inspect generated tiles, edit a loop or test a map. On narrow tabs choose **More**. [Walk through the nine Studio tools and workflows](Documentation~/StudioTools.md)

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

[Workshop walkthrough and 80 additional features](Documentation~/Workshop.md)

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

## Install from Git

Use one URL for **Unity 6.3 and 6.7**. Open **Window → Package Management → Package Manager → + → Install package from git URL** and paste this URL.

```text
https://github.com/Jaryn2/Tilekin-Studio.git?path=/package
```

If you're on an older Git build, submit the same URL again to fetch the update. If you installed a custom package in Assets, back up any local changes and remove the old Tilekin source before switching. Keep your exported designs and artwork.

Open **Tools → Tilekin → Version Manager** or click **Version Manager** on the Studio start screen. Check the active Unity version, Tilekin build and resolved Tilemap Extras version. Unity handles dependency resolution. The manager compares the result with the tested versions for your Editor. Open **Package Manager** to review Tilemap Extras before changing its version.

For future updates, save your draft and choose **Update from Git**. This fetches the latest main branch for the URL above. Pinned revisions, forks, local installs and tarballs keep their existing update method. **Refresh status** only reads the current installation.

## Install from a download

For a tarball installation use **Package Manager**. Keep **com.tilekin.pixel-tileset-maker-8.1.0-rc.1-6000.3.tgz** in a permanent location. Open Window → Package Management → Package Manager, use the + menu, select **Install package from tarball** and choose this .tgz file. Unity resolves the manifest dependencies including 2D Sprite, 2D Tilemap Editor and 2D Tilemap Extras 6.0.3.

If you prefer editable source under Assets/Tilekin, enable the built-in **Audio** module and install **2D Sprite**, **2D Tilemap Editor** and **2D Tilemap Extras 6.0.3** through Package Manager first. Then choose Assets → Import Package → Custom Package and import **Tilekin-8.1.0-rc.1-6000.3.unitypackage**. Installing both formats duplicates assemblies.

## Update an existing project

Use the same installation format as the old version. For a tarball, select the matching new tarball in Package Manager. For an existing Assets/Tilekin folder, back up local code changes, update Tilemap Extras and reimport the custom package. For Git installs, use the same URL across Unity 6.3 and 6.7. When upgrading the Editor from 6000.3 to 6000.7 with a downloaded archive, select the 6000.7 distribution. Keep existing Design assets, exported PNGs, Tilemaps and prefabs. Existing script identifiers are preserved. New style fields are additive. Original Tilekin designs open with Tools → Tilekin → Classic Maker.

## Check the installation

Run **Tools → Tilekin → Diagnostics → Verify Studio export**. It creates a new sample folder inside Assets and checks slicing, rules, animation timing, collision data, brush updates and prefabs. For an interactive check, double-click its Design, drag the Sample prefab into a scene, then enter Play mode. In the sample's Season Player component, switch from Summer to Winter and check the water animation.

## Create a set from one tile

1. Open **Tools → Tilekin → Studio** and select **One tile**. Choose the pixel size, **Ground**, **Path**, **Platform** or **Isometric**, then an edge style.
2. Choose **Draw a tile** or **Import PNG**. You can also drop a square PNG or a sliced sprite from a PNG in Assets onto the example map. For a quick test, import the 16 px Source.png from First terrain with Ground and Grass selected.
3. **Source** updates the set as you draw. Try **Fill tile** first, pick a second color and draw details. Right-click to sample ink. Paint the map on the left, then click **Side**, **Outer** or **Inner** to inspect a connection.
4. **Edges** adjusts the border width, roughness and corner shape. **Color** adjusts the whole set and optional background. Click **Advanced** for layers, animation, patterns or individual pixel overrides. **Guided** returns to the same design.
5. **Export → Build Unity set** creates the connected brush, optional Rule Tile, palette, sample prefab, sprites and editable design. Use **Save** to keep an editable design without exporting. Save your draft before starting a different set.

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

## Try a biome

1. Open **Tools → Tilekin → Studio**. Maximize the window or use the scrollbars. Choose Browse presets, Ground and Clover Coast. Click Edit, then Advanced.
2. Paint land with the left button. Shift-drag or right-drag to remove it. Switch to Sheet and click a sprite to inspect it.
3. Choose Surface in Layers and search for Grass. In Color, change the fourth swatch, press **Shade from midtone** and lock its color. Switch to Whole set for overall darkness.
4. Add a Decoration layer, search for Pine and try Single. Adjust frequency and size. Use Motion to preview the animation. **Save** makes a project asset. Share JSON makes a portable copy.
5. Choose **Build Unity set** and pick a parent folder inside Assets. Drag the generated Sample prefab into the scene. Open Window → 2D → Tile Palette and choose the set's Palette. Its first cell is the terrain brush. Use the second cell for the base, third for the native Rule Tile, and fourth for a standalone animated interior when present.
6. Choose **Tools → Tilekin → Diagnostics → Verify Studio export** to create a test set and check the live importer, collision, brush updates, rules and prefabs. This leaves a usable example under Assets.

See the [Studio handbook](Documentation~/Guide.md), [feature checks](Documentation~/Feature-Audit.md) and [Classic guide](Documentation~/Classic.md).
