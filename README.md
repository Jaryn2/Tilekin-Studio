# Tilekin Studio

Draw or import one tile to create a connected tileset with automatic sides, outer corners and inner corners.

![Comparing versions in AI Workspace](AI-Workspace.png)

**8.1 API release candidate** · Open **Tools → Tilekin → AI Workspace**. Start offline or choose Codex for optional prompt-based edits. Compare versions and export your favorite. [Setup, data sharing and troubleshooting](package/Documentation~/Integrations.md) · [Test coverage](API-RC.md)

[Open the offline guide source](package/Documentation~/StartHere.html) or choose **Tools → Tilekin → User Guide** in Unity.

**Integrations** · [50 integration features](INTEGRATIONS.md) · [Start the Studio 8 walkthrough](package/Documentation~/Studio8.md) · [Get help and report bugs](https://github.com/Jaryn2/Tilekin-Guide)

Open **Tools → Tilekin → Integrations** for offline suggestions, optional MCP and local REST. [Read the developer guide](package/Documentation~/Integrations.md). This preview is separate from [8.0 RC1](https://github.com/Jaryn2/Tilekin-Studio/releases/tag/v8.0.0-rc.1).

**Getting started** · Choose **New project** on Home. In Advanced, find Variations, Style library, Quality check and Project safety under **Tools**. For fixed pieces without Tilekin scripts choose **Export assistant → Unity set → Unity Standard**.

![Four saved terrain variations](Variations.png)

[100-step launch plan](LAUNCH-PLAN.md) · [Troubleshooting](package/Documentation~/Troubleshooting.md)

Open **Advanced → Compare** to pin the current design and inspect edits. **Tools → Workshop** pairs setting examples and lists favorites and recent adjustments. Choose **Tools → Export assistant** to check files and create a Unity set, append to an existing palette, save a PNG or export for another engine.

![Before and after in Compare](Compare.png)

Open **Tools → Tilekin → Tutorials** or choose **Tutorials** on Home. Choose from 24 interactive lessons. Try **Terrain → Explore the Workshop** or **Terrain → Make platformer tiles**, then use **Unity → Unity Tile Palette** to export your current Advanced design. Follow the highlight or press **Show me** to find the control again.

Use **Advanced → Tools → Examples** to explore ten worlds or **Map → Play this map** to try a layout. Press **Cmd+K** or **Ctrl+K** in Advanced to find commands. Back up your project first. The default Git URL follows the test build. Append `#stable` for the last stable build or `#v7.0.0` to pin the previous release.

![Playing a sloped platform map in the editor](Playtest.png)

[100-step polish plan](POLISH-PLAN.md) · [Release plan](RELEASE-PLAN.md) · [Preview downloads](https://github.com/Jaryn2/Tilekin-Studio/releases/tag/v8.1.0-preview.1) · [Previous release](https://github.com/Jaryn2/Tilekin-Studio/releases/tag/v7.0.0)

## Choose a workspace

Open **Advanced → Tools** to inspect generated tiles, edit a loop or test a map. On narrow tabs choose **More**. [Walk through the nine Studio tools and workflows](package/Documentation~/StudioTools.md)

![Compare an edge before applying a new variation](Tiles.png)

Drag frames to change playback order. Drag the bars below them to adjust timing. Use the **4 × 4 timing test** to see how the movement looks when painted together.

![Editing water animation in Timeline](Timeline.png)

Open **Tools → Tilekin → Studio**. Choose either card to resume that workspace. To bring an existing Classic set across, use **Continue in Advanced** inside Classic.

| I want to… | Choose | First step |
| --- | --- | --- |
| Make a map quickly | **Classic** | Pick Clover Cay, paint across the water and right-drag to erase. |
| Build platforms or customize layers | **Advanced** | Try Platform → Wall → Bricks and change the wall color. |
| Draw or import a source | **One tile** | Match your source size, pick a terrain and choose Draw a tile or Import PNG. |
| Edit a Studio draft in steps | **Guided** | Change the edges and switch back to Advanced to see the same design. |
| Reopen a project asset | **Open design** | Choose a Classic or Studio design saved inside this project. |

![Classic map and color controls](Classic.png)

### Try the included examples

In Package Manager, select Tilekin, open **Samples** and import **First terrain**. For an editable custom package use **Assets/Tilekin/Samples/FirstTerrain**. Open **Start.md** in the sample folder. **Source.png** is a 16 px fill, **Grassland.json** and **Star meadow design.json** are Studio designs, and **Woodcut.json** is a reusable style. Load designs from **Home → Open JSON** and styles from **Advanced → Style → Load style**.

### Paint straight from a Unity Tile Palette

1. In Classic or Advanced, select **Sheet** to preview the export. Use **Hollow** to see outer edges, inner corners and the isolated tile together. The small loop and cross show paths. Junctions sit below them and the ten fills are on the far right. Choose **Compact** for the original 8 × 8 order.
2. Click **Add to Tile Palette** below the preview, or use **Guided → Export**. Choose **Create new palette** or **Append to** an existing writable palette in Assets with the same grid layout.
3. In Unity's **Tile Palette**, pick the top-left brush to connect edges while painting. Pick a piece below the blank row to paint that exact shape. Fixed pieces keep their animation and do not adapt to neighbors.
4. Select a scene Tilemap as the active target and paint. Appended sets go below the existing tiles. Zoom out if they are outside the current view.

Tilekin saves the supporting assets under **Assets/Tilekin Exports**. Keep that folder with your palette. **Build Unity set** lets you choose your own output folder and creates a fresh palette. **Save PNG** writes the sprite sheet alone.

![Hollow sprite sheet with paths, junctions and fill tiles](Hollow.png)

### Rule Tile settings

Rule Tiles are on by default. Open **Advanced → Build**, **Workshop → Export**, **Guided → Export** or **Classic → Texture & Output**. Click **Rule Tiles on** to turn them off. The **Add to Tile Palette** menu also has an **Include Rule Tile** checkbox. The choice is saved with the design.

With rules on, paint the **third cell in the top row** of the generated palette. A matching neighbor is another copy of this same Rule Tile. The first cell is the regular connected Brush. Paint each connected area with one type. Turning rules off leaves the third cell empty and keeps the Brush, fixed pieces and any animation shortcut.

![Testing a custom Rule Tile in Advanced](RuleTiles.png)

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

[Workshop walkthrough and 80 additional features](package/Documentation~/Workshop.md)

![Workshop setting preview in Unity](Workshop.png)

[Implementation and acceptance plan](ROADMAP.md)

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

![The same tileset with editable Classic layers in Advanced](Transfer.png)

### What gets saved

Classic and Advanced each have **one local draft per project**. Guided shares Advanced. Home shows both maps. Use Home to resume either draft. After the transfer, editing one copy leaves the other unchanged.

After a short pause in editing, when switching workspaces and on window close, Tilekin writes the drafts to `UserSettings/Tilekin/Workspace.json`. It keeps the previous checkpoint as `Workspace.json.bak`. Local drafts can disappear when cleaning project settings. Before changing a preset, opening another file or sharing a project, use **Save design** in Classic or **Save** in Advanced or Guided. These create independent assets. Use **Apply canvas** or **Save copy to design** before saving pixel work to an asset.

## Install from Git

Use the integration branch for API testing. The default branch remains separate.

Use one URL for **Unity 6.3 and 6.7**. Open **Window → Package Management → Package Manager → + → Install package from git URL** and paste this URL.

```text
https://github.com/Jaryn2/Tilekin-Studio.git?path=/package#integrations/8.1-preview
```

If you're on an older Git build, submit the same URL again to fetch the update. If you installed a custom package in Assets, back up any local changes and remove the old Tilekin source before switching. Keep your exported designs and artwork.

Open **Tools → Tilekin → Version Manager** or click **Version Manager** on the Studio start screen. Check the active Unity version, Tilekin build and resolved Tilemap Extras version. Unity handles dependency resolution. The manager compares the result with the tested versions for your Editor. Open **Package Manager** to review Tilemap Extras before changing its version.

For an unpinned main installation, save your draft and choose **Update from Git**. To test this branch, keep its revision suffix. Pinned revisions, forks, local installs and tarballs keep their existing update method. **Refresh status** only reads the current installation.

## Previous preview downloads

For the AI workspace use the Git URL above.

| Unity Editor | Recommended download | Editable .unitypackage | 2D Tilemap Extras | Tilekin |
| --- | --- | --- | --- | --- |
| **6000.7** | [Package Manager (.tgz)](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v8.1.0-preview.1/com.tilekin.pixel-tileset-maker-8.1.0-preview.1-6000.7.tgz) | [Custom Package](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v8.1.0-preview.1/Tilekin-8.1.0-preview.1-6000.7.unitypackage) | 10.0.2 | 8.1.0-preview.1 |
| **6000.3** | [Package Manager (.tgz)](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v8.1.0-preview.1/com.tilekin.pixel-tileset-maker-8.1.0-preview.1-6000.3.tgz) | [Custom Package](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v8.1.0-preview.1/Tilekin-8.1.0-preview.1-6000.3.unitypackage) | 6.0.3 | 8.1.0-preview.1 |
| **2022.3** | [Package Manager (.tgz)](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.0.0/com.tilekin.pixel-tileset-maker-4.0.0.tgz) | [Custom Package](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.0.0/Tilekin-4.0.0.unitypackage) | 3.1.3 | 4.0.0 |

[Unity 6 installers, style examples and guides](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v8.1.0-preview.1/Tilekin-Studio-8.1-Preview1-Unity6.zip) · [All releases](https://github.com/Jaryn2/Tilekin-Studio/releases)

## Create a set from one tile

![Source tile, connected shapes and test map](SingleTile.png)

1. Open **Tools → Tilekin → Studio** and select **One tile**. Choose the pixel size, **Ground**, **Path**, **Platform** or **Isometric**, then an edge style.
2. Choose **Draw a tile** or **Import PNG**. You can also drop a square PNG or a sliced sprite from a PNG in Assets onto the example map. For a quick test, import the 16 px Source.png from First terrain with Ground and Grass selected.
3. **Source** updates the set as you draw. Try **Fill tile** first, pick a second color and draw details. Right-click to sample ink. Paint the map on the left, then click **Side**, **Outer** or **Inner** to inspect a connection.
4. **Edges** adjusts the border width, roughness and corner shape. **Color** adjusts the whole set and optional background. Click **Advanced** for layers, animation, patterns or individual pixel overrides. **Guided** returns to the same design.
5. **Export → Build Unity set** creates the connected brush, optional Rule Tile, palette, sample prefab, sprites and editable design. Use **Save** to keep an editable design without exporting. Save your draft before starting a different set.

## One map, six styles

![The same connected islands in six editable styles](Styles.png)

Top row, left to right — Woodcut, Porcelain and Quilt. Bottom row — Night lights, Sea glass and Handheld.

## Advanced workspace

Open **Tools → Tilekin → Studio** and click **Advanced** on Home or in Guided. The left side shows the starting sets and live preview. On the right, select a layer by name. Click one of its six swatches to edit a single shade, or choose a color below the library to recolor the layer. Adjust **Hue**, **Saturation** and **Darkness** while you paint.

### Make a platform

1. Click **Platform** at the top left to change the current layout. To start fresh, pick a **Starting sets** thumbnail. Save your draft first because a thumbnail replaces the layers.
2. Select **Paint → Ledges** for a sample map of floating platforms and cliffs. This replaces the preview map.
3. Click **Wall** on the right and try **Bricks**. A **+** on a shortcut adds the missing layer. Try **Top** for the walking surface, **Edge** for the rim, **Corners** for its shape and **Details** for decorations.
4. Under **Setup**, adjust **Elevation** to change the depth of the face. Use **Sheet** to inspect the resulting tiles. Choose **Save** to keep an editable design, **Save PNG** for the sheet or **Build Unity set** for a playable set.

![Platform wall colors and materials](Platform.png)

## Advanced pattern drawing

1. Open **Tools → Tilekin → Studio** and choose **Advanced → Setup → New blank terrain**. The map and resolution stay in place. Set the Surface color in **Style → Patterns**. Enable Base for a second field of color or leave it hidden for transparency.
2. Choose **+ Draw pattern**. Pick an ink and drag in the grid. Right-drag erases. Edit the ink color to change every mark made with it. Switch between Paint, Sheet and Tile to check the results.
3. Try **Where → Border**, turn on **Follow edge**, and set Band width to 3. The first three rows of the pattern now run along the terrain edge. Use **North** for a grass fringe or **South** for a hanging border.
4. Choose **Contour → Cut → Drawn**. Drag across the profile to carve into exposed edges. Add one pixel of ink and two pixels of bevel, then move the light angle. Set **Finish → Recolor** to 100 and choose a dither to unify the colors.
5. **Save style** stores the reusable appearance. **Save** keeps the entire map and layer setup. **Build Unity set** exports the result.


## Edit the flower motif

Open **Tools → Tilekin → Studio**, select **Open JSON** on Home and choose **Samples/Star meadow design.json**. Select **Advanced → Style → Patterns → Flowers**. Draw on the grid or change an ink. Then go to **Contour** and drag the green profile to change the shoreline.

Use **Advanced → Style → Load style** for the other seven JSON files. They change the look of your current terrain. The PNG is the exported sprite sheet for the flower example.

## Install one package

For an offline installer, choose one format below. Unity still needs access to any uncached registry dependencies.

1. Pick your Unity version and download its **.tgz**. Keep the archive in a stable location.
2. Open **Window → Package Management → Package Manager**. Choose **+ → Install package from tarball** and select the file. The manifest requests the matching 2D dependencies.
3. Open **Tools → Tilekin → Studio**. Select One tile or Browse presets. Choose **Export → Build Unity set** to create a Tile Palette and sample prefab.

For editable files in `Assets/Tilekin`, enable the built-in **Audio** module and install **2D Sprite**, **2D Tilemap Editor** and the matching **2D Tilemap Extras** first. Then import the **.unitypackage** with **Assets → Import Package → Custom Package**. Installing both formats causes duplicate assemblies.

When updating a project, keep the same installation format. Back up local edits to Tilekin source before replacing it. The Unity 6 builds preserve the previous script GUIDs and serialized design fields.

For Unity 2022.3 use the [original installation guide](https://github.com/Jaryn2/Tilekin-Studio/blob/v4.0.0/package/README.md).

[Studio handbook](package/Documentation~/Guide.md) · [Classic guide](package/Documentation~/Classic.md) · [Feature checklist](package/Documentation~/Feature-Audit.md)

## Verification

23,247 Studio checks and 384 Classic configurations passed. Unity 6000.7 painting tests verified randomized and synchronized starts across save, reload and Play Mode. The source tests cover six sizes, six edge treatments, all 256 neighbor masks, exact fills, palette constraints, reloads, seams and variant boundaries. Editor and player assemblies compiled for Unity 6000.3.31f1 and 6000.7.1f1. Unity 6000.7.1f1 also passed a PNG round trip, export, brush and Play Mode tests. Automated clicks exercised all seven Advanced tabs, switching to Platform, changing a wall material and its colors, compact navigation and returning to Guided. Unity 6000.3.31f1 and 6000.7.1f1 on macOS each ran the ten example scenes and three Play Mode cycles with domain reload disabled. Unity 6000.7 testing also covered the Git install, Version Manager, switching the two workspaces and restoring both drafts after closing the window and restarting Unity.

## Build from source

The Git manifest in `package/` declares Unity 6000.3 as the minimum and Tilemap Extras 6.0.3 as the dependency. In a clean 6000.7 project Unity resolved Tilemap Extras 10.0.2. The build script prepares a separate 6000.7 manifest and matching documentation. The C# compiler selects the sprite physics API for the current Unity version.

Run these commands from the repository root with Python 3.9+ and .NET 8. The first command creates both installer formats in `dist/` and checks the packaged assets. The other two run the generator tests independently of the Unity Editor.

```sh
python3 build.py
dotnet run --project qa -c Release
dotnet run --project tests -c Release
```
