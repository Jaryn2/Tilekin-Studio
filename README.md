# Tilekin Studio

Paint a small map, adjust its terrain and export a Unity tileset. Start with blank terrain or one of 104 presets across 26 biomes, edit layers and palettes, then export sprite sheets, animated brushes, Rule Tiles and sample prefabs.

## Downloads

| Unity Editor | Recommended download | Editable .unitypackage | 2D Tilemap Extras | Tilekin |
| --- | --- | --- | --- | --- |
| **6000.7** | [Package Manager (.tgz)](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.2.0/com.tilekin.pixel-tileset-maker-4.2.0-6000.7.tgz) | [Custom Package](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.2.0/Tilekin-4.2.0-6000.7.unitypackage) | 10.0.2 | 4.2.0 |
| **6000.3** | [Package Manager (.tgz)](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.2.0/com.tilekin.pixel-tileset-maker-4.2.0-6000.3.tgz) | [Custom Package](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.2.0/Tilekin-4.2.0-6000.3.unitypackage) | 6.0.3 | 4.2.0 |
| **2022.3** | [Package Manager (.tgz)](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.0.0/com.tilekin.pixel-tileset-maker-4.0.0.tgz) | [Custom Package](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.0.0/Tilekin-4.0.0.unitypackage) | 3.1.3 | 4.0.0 |

[Unity 6 installers, style examples and guides](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.2.0/Tilekin-Studio-4.2-Unity6.zip) · [All releases](https://github.com/Jaryn2/Tilekin-Studio/releases)

## One map, six styles

![The same connected islands in six editable styles](Styles.png)

Top row, left to right — Woodcut, Porcelain and Quilt. Bottom row — Night lights, Sea glass and Handheld.

## Draw a tileset from scratch

1. Open **Tools → Tilekin → Studio** and choose **New blank terrain**. The map and resolution stay in place. Set the Surface color in **Style → Patterns**. Enable Base for a second field of color or leave it hidden for transparency.
2. Choose **+ Draw pattern**. Pick an ink and drag in the grid. Right-drag erases. Edit the ink color to change every mark made with it. Switch between Map, Sheet and Tile to check the results.
3. Try **Where → Border**, turn on **Follow edge**, and set Band width to 3. The first three rows of the pattern now run along the terrain edge. Use **North** for a grass fringe or **South** for a hanging border.
4. Choose **Contour → Cut → Drawn**. Drag across the profile to carve into exposed edges. Add one pixel of ink and two pixels of bevel, then move the light angle. Set **Finish → Recolor** to 100 and choose a dither to unify the colors.
5. **Save style** stores the reusable appearance. **Save design** keeps the entire map and layer setup. **Build Unity set** exports the result.


## Edit the flower motif

Open **Tools → Tilekin → Studio**, select **Open JSON** in the top bar and choose **Samples/Star meadow design.json**. Select **Style → Patterns → Flowers**. Draw on the grid or change an ink. Then go to **Contour** and drag the green profile to change the shoreline.

Use **Style → Load style** for the other seven JSON files. They change the look of your current terrain. The PNG is the exported sprite sheet for the flower example.

## Install one package

1. Pick your Unity version and download its **.tgz**. Keep the archive in a stable location.
2. Open **Window → Package Management → Package Manager**. Choose **+ → Install package from tarball** and select the file. The manifest requests the matching 2D dependencies.
3. Open **Tools → Tilekin → Studio**. Load Clover Coast, paint land in the preview and adjust the palette under Color. Choose **Build Unity set** to create a Tile Palette and sample prefab.

For editable files in `Assets/Tilekin`, install **2D Sprite**, **2D Tilemap Editor** and the matching **2D Tilemap Extras** first. Then import the **.unitypackage** with **Assets → Import Package → Custom Package**. Installing both formats causes duplicate assemblies.

When updating a project, keep the same installation format. Back up local edits to Tilekin source before replacing it. The Unity 6 builds preserve the previous script GUIDs and serialized design fields.

For Unity 2022.3 use the [original installation guide](https://github.com/Jaryn2/Tilekin-Studio/blob/v4.0.0/package/README.md).

[Studio handbook](package/Documentation~/Guide.md) · [Classic guide](package/Documentation~/Classic.md) · [Feature checklist](package/Documentation~/Feature-Audit.md)

## Verification

Tilekin passed 3,641 Studio checks and 384 Classic configurations. Both Unity versions passed external Editor and player compilation. A clean Unity 6000.7.1f1 project passed package installation, export and a Play Mode season change with a custom animated design. Unity 6000.3.31f1 was compile-tested only. Direct mouse interaction remains unverified. Run **Tools → Tilekin → Verify Studio export** to create and validate a sample in your project.

## Build from source

The shared source in `package/` defaults to the 6000.3 manifest. The build script prepares a separate 6000.7 manifest and matching documentation. The C# compiler selects the sprite physics API for the current Unity version.

Run these commands from the repository root with Python 3.9+ and .NET 8. The first command creates both installer formats in `dist/` and checks the packaged assets. The other two run the generator tests independently of the Unity Editor.

```sh
python3 build.py
dotnet run --project qa -c Release
dotnet run --project tests -c Release
```
