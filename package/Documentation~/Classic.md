# Tilekin Classic guide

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

[Workshop walkthrough and 80 additional features](Workshop.md)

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

Open **Tools → Tilekin → Studio → Classic**. Select **Home** to see your last two maps. **Continue in Advanced** creates an editable Studio copy of the Classic set. Use **Save design** for an editable asset before changing presets. For the illustrated walkthrough, open **Tools → Tilekin → User Guide**.

For side-view platforms, open **Tools → Tilekin → Studio → Advanced → Platform**. Select **Wall** to change the cliff face. Classic Maker and Studio keep separate drafts.

### Continue a Classic set in Advanced

1. In **Classic**, click **Continue in Advanced** next to Home. Your map, title, colors, tile size, seed, animation and collider settings come across. The original remains editable in Classic.
2. In **Layers**, select **Base**, **Surface**, **Edge** or **Accent**. The four source layers keep their original order and 16 px logical grid at every export size. Their six swatches include your Classic color adjustments. Advanced sliders start at zero so you can add new adjustments. Use **+ Add** to layer on decorations, effects or artwork. In **Motion**, turn off **Classic only** to add an effect.
3. Choose **Save** to keep a permanent Studio design. To return to it later, open **Home → Resume Advanced**. Clicking **Continue in Advanced** again with the same unchanged Classic source resumes the current transferred draft.

Changing Classic after a transfer leaves your Advanced edits alone. Continuing from a changed source starts a fresh copy. Use **Home → Projects → History** to bring back a previous Advanced draft. Restoring one also archives the current draft. History lives in `UserSettings/Tilekin/History` on this computer. Save named assets for permanent copies.

## Building terrain

Each design combines a connected foreground with an optional inset edge, scattered accents and a base. Try **Saltwater Pier** with the base disabled, then paint the pier on a higher Tilemap above a water layer. For a path through a lawn, load **Dune Trail** and change Base to Meadow. For ice over lava, load **Frostfall** and change Base to Lava. The preview always uses the same cells as the painted sample.

- **Layer labels** switch the color controls. The library targets Surface except when Base is selected. A layer toggle hides that part. With Edge off, the surface uses complete square cells.
- **Dye swatches** replace the selected ramp with six related tones. The six small fields on a layer row let you pick exact colors. Changing one bakes its current local adjustments into that ramp. Global adjustments still apply. Reset color restores the active group. If switching material leaves an old dye in place, select the layer and reset its color.
- **Hue** shifts color around the wheel. **Saturation** at −100 removes color. **Darkness** above zero darkens, and below zero lightens toward white. Whole-set and local adjustments combine before clamping. Flower stems use the surface ramp, while petals use Accent.
- **Edge width** controls the border at the original resolution. Roughness breaks up edges on organic trims. Hard kerbs and ink use geometric edges. **Accents %** is the probability for each generated variant. A tile may skip an accent if it cannot fit. **New seed** varies the texture and decoration layout. Keep the seed to reproduce a design.
- **Animation** bakes four frames for liquid, foam and glimmer designs. Other designs use one frame. Pause only affects the preview. Speed multiplies the Tilemap's animation frame rate. The sample uses a frame rate of 1.
- **Grid collider** gives the foreground brush a full-cell collider and adds TilemapCollider2D to the sample. Add that component yourself on existing maps when collision is needed. Transparent corners still collide within a solid cell.
- All art uses **16 × 16 logical pixels**. 32, 48 and 64 px are crisp integer enlargements. One cell occupies one world unit. Use point filtering, no compression, no mipmaps and a pixel-aligned camera.

## Sheet format

Hollow uses a 20 × 8 grid per frame. At 16 px that gives a 320 × 128 PNG or 320 × 512 for four frames. Frames stack from top to bottom. Repeated edges reuse a sprite in Unity. Blank space separates the groups. For manual slicing use the tile size with zero offset and padding. Compact keeps the original 8 × 8 layout and slot order listed below. Sprite names end in the zero-based frame number.

| Slots | Contents |
| --- | --- |
| 0–45 | Exposed configurations ordered by canonical mask. The first cell is isolated. |
| 46–55 | Ten connected interior variants, including mask 255 at index 46. |
| 56–63 | Eight base variants. These slots remain transparent and unsliced when Base is off. |

Neighbour bits run clockwise from north with weights 1, 2, 4, 8, 16, 32, 64, 128. A diagonal counts only when both adjacent sides touch. The 256 possible inputs reduce to 47 distinct connections. The included Connections class exposes Mask and Index. Choice of interior and base variants is deterministic per map coordinate and seed.

Only copies of the same foreground brush connect. One design expresses one surface-to-base transition. For same-map junctions use Workshop → Transitions. For multiple overlapping materials, use separate Tilemaps with transparent edges and adjust the Tilemap Renderer sorting order. A full-cell base painted next to a terrain cell matches its baked background. Animation speed belongs to the brush, independent of the PNG.

## Runtime use

Assign a generated Brush asset in the Inspector. Its neighbour and animation logic runs without an editor assembly. Reference Tilekin.Runtime if using your own assembly definition.

```csharp
using Tilekin;
using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class PaintPath : MonoBehaviour
{
    public Tilemap map;
    public TerrainBrush terrain;

    void Start()
    {
        for (int x = 0; x < 8; x++)
            map.SetTile(new Vector3Int(x, 0, 0), terrain);
    }
}
```

For custom rendering, create a Recipe with Recipe.Preset(0), then call new PixelForge(recipe).Sheet(0). Each frame returns 128 × 128 row-major RGB integers, with −1 for transparent. Instantiate a new PixelForge after changing colors. The generator has no dependency on UnityEditor.

## Troubleshooting

- A missing Unity.2D.Sprite.Editor reference means 2D Sprite is missing. Open Package Manager and install **2D Sprite**. For a missing Tile Palette menu, install **2D Tilemap Editor**. Both are declared by the tarball.
- If the Palette window was already open during import, reopen it. Alternatively, drag the exported Brush and Base assets directly into an editable palette.
- Painting sliced sprites individually produces static tiles. Choose the generated brush for automatic corners. Replacing a design snapshot does not update existing brush assets. Each build creates a fresh set.
- In a project with custom import rules, check that no AssetPostprocessor overrides the texture's Sprite Multiple settings. The verification command reports missing slices in the Console.
- Each sample contains a Grid and Tilemap. Use your scene's camera and lighting. A lit 2D material in URP needs an appropriate light or an unlit sprite material.
- If you see duplicate assembly errors, keep just one installation. Back up your project before changing installation method.

## Reference material

The modular editing workflow was informed by [Pixel Hero Maker](https://assetstore.unity.com/packages/2d/characters/pixel-hero-maker-250116). This independent implementation includes no art or code from that product.

Unity documents the [Sprite Editor data provider](https://docs.unity3d.com/Packages/com.unity.2d.sprite@1.0/manual/DataProvider.html), [TileBase callbacks](https://docs.unity3d.com/6000.3/Documentation/Manual/Tilemap-ScriptableTiles-TileBase.html) and [local package installation](https://docs.unity3d.com/6000.3/Documentation/Manual/upm-ui-tarball.html).
