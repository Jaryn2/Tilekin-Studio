# Tilekin Studio

Paint a small map, adjust its terrain and export a Unity tileset. Start from 104 presets across 26 biomes, edit layers and palettes, then export sprite sheets, animated brushes, Rule Tiles and sample prefabs.

## Downloads

| Unity Editor | Recommended download | Editable .unitypackage | 2D Tilemap Extras | Tilekin |
| --- | --- | --- | --- | --- |
| **6000.7** | [Package Manager (.tgz)](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.1.0/com.tilekin.pixel-tileset-maker-4.1.0-6000.7.tgz) | [Custom Package](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.1.0/Tilekin-4.1.0-6000.7.unitypackage) | 10.0.2 | 4.1.0 |
| **6000.3** | [Package Manager (.tgz)](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.1.0/com.tilekin.pixel-tileset-maker-4.1.0-6000.3.tgz) | [Custom Package](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.1.0/Tilekin-4.1.0-6000.3.unitypackage) | 6.0.3 | 4.1.0 |
| **2022.3** | [Package Manager (.tgz)](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.0.0/com.tilekin.pixel-tileset-maker-4.0.0.tgz) | [Custom Package](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.0.0/Tilekin-4.0.0.unitypackage) | 3.1.3 | 4.0.0 |

[Unity 6 bundle with both installers, artwork and offline playground](https://github.com/Jaryn2/Tilekin-Studio/releases/download/v4.1.0/Tilekin-Studio-4.1-Unity6.zip) · [All releases](https://github.com/Jaryn2/Tilekin-Studio/releases)

![Clover Coast sample terrain](Clover-Coast.png)

## Install one package

1. Pick your Unity version and download its **.tgz**. Keep the archive in a stable location.
2. Open **Window → Package Management → Package Manager**. Choose **+ → Install package from tarball** and select the file. The manifest requests the matching 2D dependencies.
3. Open **Tools → Tilekin → Studio**. Load Clover Coast, paint land in the preview and adjust the palette under Color. Choose **Build Unity set** to create a Tile Palette and sample prefab.

For editable files in `Assets/Tilekin`, install **2D Sprite**, **2D Tilemap Editor** and the matching **2D Tilemap Extras** first. Then import the **.unitypackage** with **Assets → Import Package → Custom Package**. Installing both formats causes duplicate assemblies.

When updating a project, keep the same installation format. Back up local edits to Tilekin source before replacing it. The Unity 6 builds preserve the previous script GUIDs and serialized design fields.

For Unity 2022.3 use the [original installation guide](https://github.com/Jaryn2/Tilekin-Studio/blob/v4.0.0/package/README.md).

[Studio handbook](package/Documentation~/Guide.md) · [Classic guide](package/Documentation~/Classic.md) · [Feature checklist](package/Documentation~/Feature-Audit.md)

## Verification

The editor and player code compiled against Unity 6000.3.31f1 and 6000.7.1f1 assemblies outside Unity. Both asset-opening callbacks matched the Editor signatures. Each build passed 3,389 Studio generator checks and 384 Classic configurations.

Live package import and Play Mode still need a Unity Editor check. Run **Tools → Tilekin → Verify Studio export** to generate and validate a sample in Assets. Drag its Sample prefab into a scene, enter Play Mode and change the season to check sprite updates and animation.

## Build from source

The shared source in `package/` defaults to the 6000.3 manifest. The build script prepares a separate 6000.7 manifest and matching documentation. The C# compiler selects the sprite physics API for the current Unity version.

Run these commands from the repository root with Python 3.9+ and .NET 8. The first command creates both installer formats in `dist/` and checks the packaged assets. The other two run the generator tests independently of the Unity Editor.

```sh
python3 build.py
dotnet run --project qa -c Release
dotnet run --project tests -c Release
```
