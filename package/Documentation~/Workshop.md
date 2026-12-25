# Tilekin Workshop

Open **Tools → Tilekin → Studio → Advanced**. In a narrow tab, choose **Customize**. Select **Workshop** beside **Editor**. To bring a Classic set across, choose **Continue in Advanced** inside Classic.

## Find a setting

Press **Cmd+F** on Mac or **Ctrl+F** on Windows in Advanced to focus **Search Workshop**. Type `water`, select **Ripples** with the arrow keys and press **Enter**. The result opens Environment and highlights the setting. **Esc** clears the search. To try a platform slope, search for `slope` and open **Rise %**. When a setting needs another option first, Tilekin gives you a hint. Searching never enables the option for you.

The layout button beside search lets you choose **Automatic**, **Sidebar**, **Categories** or **Compact**. Automatic uses a sidebar in wide tabs, two rows of categories in medium tabs and a page menu with arrows in small tabs. Tilekin remembers your preference and uses a smaller layout when space runs out. Select **Editor** to return to your previous tab.

Click a section heading to fold it. Use **Starting sets** above the map to reveal the terrain and preset choices. Very short tabs hide the comparison automatically. Make the tab taller to see it again.

| Group | Pages |
| --- | --- |
| Terrain | Materials, Shape, Transitions |
| Artwork | Pixels, Color, Details |
| World | Variations, Animation, Environment |
| Project | Physics, Library, Export |

The Workshop edits your current design. Save an editable asset before you experiment. **Library → Save snapshot** keeps a local checkpoint, including your map and scratch image. **Save PNG** writes art only. **Build Unity set** creates assets under a folder of your choice. The standard terrain brush, the separate transition palette and the optional World Effects component have different jobs.

## Rule Tile settings

Rule Tiles are on by default. Open **Advanced → Build**, **Workshop → Export**, **Guided → Export** or **Classic → Texture & Output**. Click **Rule Tiles on** to turn them off. The **Add to Tile Palette** menu also has an **Include Rule Tile** checkbox. The choice is saved with the design.

With rules on, paint the **third cell in the top row** of the generated palette. A matching neighbor is another copy of this same Rule Tile. The first cell is the regular connected Brush. Paint each connected area with one type. Turning rules off leaves the third cell empty and keeps the Brush, fixed pieces and any animation shortcut.

**Try a custom edge.** Open **Rule settings**. In **Test neighbors**, choose **Top edge**. Toggle squares to add or remove neighbors and watch the center piece. Click **Add rule from test**, then choose an output piece in the lower dropdown. The test grid is separate from the large map, which previews the standard Brush.

**Edit the lower grid.** Click a neighbor to cycle through **+** for the same Rule Tile, **−** for empty or a different tile, and **·** for any neighbor. Choose **Test this rule** to try it with the required neighbors present. The first matching active rule wins. Move rules with **Earlier** and **Later**. Turn off **Active** to keep an exception for later. An all-dot rule matches every cell. You can save up to 64 custom rules.

**Choose what happens next.** Custom rules run before automatic rules. **8 neighbors** generates 47 shapes with inner corners. **4 sides** generates 16 shapes and ignores diagonal gaps. Custom rules can still test diagonals. **Custom only** uses a still fallback wherever no custom rule matches.

**Interiors and animation.** Follow design uses the first fill for animated interiors and varies static fills when the design allows it. Choose one fill to pick a specific variant. Random fills uses Unity’s noise scale to pick from ten still interiors. The grid shows a representative fill. To keep the Rule Tile static, uncheck **Animate Rule Tiles**. For one custom rule use **Still**. Its Collider can follow the output piece or force None or Grid. These settings leave the regular Brush and fixed pieces alone.

**Rebuild or update.** A Studio artwork update regenerates the rules from the design, including replacing manual edits made directly to the exported Rule Tile. Keep the toggle the same for in-place updates. Build a fresh set to add or remove the Rules asset. Old palettes and painted scenes keep their previous references. PNGs contain artwork only. The transition palette has independent brushes. Batches made from presets inherit the active rule settings. Selected design assets use their own settings.

## Preview a setting

Hover over a setting to compare the two tiles above the controls. Click its little picture to **pin** the comparison while you adjust other settings. Click **Unpin** to follow the pointer again. **Hide tips** makes more room in a small tab.

Try **Materials → Block size**. At 1 px the card shows a labeled example. Move the slider to 3 px and the card compares a 1 px reference with the 3 px result on your current fill. Click the thumbnail to keep that comparison while you adjust the material blend. Changing pages resets the pin.

The small pictures beside the controls are examples. In **Shape**, gold and pink highlight changed and removed pixels. The larger card uses your draft when possible. **Example** shows a teaching sample when your artwork would look unchanged or a feature is off. **Reference** shows a comparison value for the current setting. It does not restore a previous version.

In **Variations**, color squares represent fill slots. In **Animation**, compare the moving dots to see differences in speed, direction and starting frame. The Pause button also freezes moving examples. **Environment** isolates a weather effect so you can see it even before you enable World Effects. Physics, audio, prefab and library diagrams illustrate behavior. Use Play Mode to check the result in your game.

## Make your first set

1. Start with **Setup → New blank terrain**. Choose a 16 px square. Open **Workshop → Pixels → Draw center**. Draw a full tile or use **Load PNG**. Choose **Use as center and keep links**. For an existing Classic design, keep the original center and start with step 2.
2. Select **Top → Draw Top**. Paint just the rim on the empty canvas. Click **Linked artwork → Link canvas**. Transparent space leaves the generated tile visible. **Cut painted pixels** turns the visible ink in that link into transparent holes. Rotate copies only if all sides should share the pattern.
3. Pick an outer or inner corner and repeat. Corner artwork goes over the side links. Inspect the **Sheet** view. An applied frame override replaces the whole piece, including the linked artwork. Global ink locks and shape locks run last.
4. In **Details**, choose a Studio paint layer. Draw a stencil and press **Masks → Apply canvas**. Opaque pixels allow that layer through. The corner silhouette and the four transferred Classic layers are calculated separately. Seamless mode repeats the first border of a fill on its opposite side. Turn it off when you need an asymmetric edge.
5. In **Variations**, enable **Use weights**, choose **Rare details**, and click **Paint a full test patch**. Edit individual fills to put artwork in the rare slots. Weights control the ten interiors, not the frequency of individual pixels. **Avoid repeats** excludes surrounding choices where weights allow it. It changes the observed percentages. Check **Measure 64 × 64 grid**.
6. Open **Library**, choose a category, and save a snapshot. Compare a tile with a newer version, then use **Export → Build Unity set**. Pick the connected Brush in the upper-left of its palette for position-aware variants. A fixed piece always paints its selected shape.

## Three materials on one Tilemap

Start in **Transitions → Coastal starter**. Pick Grass, Soil and Sand to preview a junction. The starter also includes Cobble and Water. Choose Water as a neighbor and scrub the foam frames. Edit each pair independently. **Build transition palette** creates a separate rectangular palette, with one space between brushes. Select the generated palette in Unity and paint different materials directly next to each other. The eight neighbors determine the joins during painting and erasing.

A transition set uses two to eight square material images. A brush connects only to others from its own set. Normal terrain and transition brushes can be used on different maps. The transition brushes synthesize and cache their own junction sprites. They use their own foam speed and have no colliders. Use a separate solid map for physics. For a straight boundary select Hard. A 3 × 3 PNG preview is an illustration of the chosen junction.

## Platformer workflow

Choose **Platform**, then **Workshop → Shape**. Enable Shape ledges and choose a profile. Use **Generate islands** to replace the preview layout. Leave transparent space below the platform for roots and vines. Use a slope on a separate set for each direction. The selected rise applies to pieces with an exposed top. A ladder is a separate set, too. Disable Base before tracing a silhouette. An opaque background counts as solid.

**Physics → Trace alpha** traces visible pixels into rectangle runs. This keeps gaps and stair steps, including decoration pixels. Use **Override** for a simpler collider on a particular shape. One-way uses a Platform Effector on the sample Tilemap. Climbing, damage and movement depend on your character controller. Set crack depth for a permanent texture or choose Breakable for runtime damage stages.

## Motion and weather

The base animation controls still set the sequence and holds. **Workshop → Animation** adds timing and motion masks. Start with at least four frames. A layer loop count of zero freezes its own movement. Use Travel on Artwork or Decoration and Loops on materials that animate, foam and decorations. A global effect can still move the composite. A motion mask freezes everything outside the painted area at frame zero. Keep both speed variation and extra rest at zero for a continuous wave. **Align flow speed** sets up shared timing. A wave phases adjacent cells. It does not simulate a fluid.

**Active %** chooses the cells that move. **Repeat %** changes the likelihood of extra rest cycles. Each cell keeps a repeatable pattern instead of rolling on every frame. **Contact** plays in response to a step in Play Mode. Studio previews the underlying animation while editing.

An animated strip is one ordinary PNG containing square frames. Set the tile size before importing. Read order is left to right, top to bottom. Use up to 16 frames without spacing or gutters. Importing this way creates a new single-tile source and archives the previous draft. A Tilekin sheet is different. In **Pixels → Extract a sheet**, each group of eight rows becomes a frame of editable overrides. Choose a blank design with neutral grading to preserve existing colors. Arbitrary grids can be split into at most 1,024 library components.

**Environment → Enable** adds optional sprite overlays to the sample in Play Mode. An effect radius keeps the active region local to the Visitor or the map center. Weather is a visual overlay. Ice also changes collider friction. Snow builds over time, growth increases coverage, and spread expands the moss or corruption field from the grid origin. Wind moves new foliage and atmospheric details. The seasonal blend duration belongs to Season Player. Change season or lighting during play, or enable its automatic day cycle.

## Use the runtime in your own scene

Select a generated foreground Brush under **Workshop → Export**. Assign a scene Tilemap and click **Connect World Effects to map**. For the sample, the component is added when needed. In the Inspector assign the player transform as **Visitor**. Adjust **Foot Offset** to land on the occupied cell at the character's feet. Keep the same design on that map. Sounds and particles use your own project assets. Effects are pooled and local. On very large maps, begin with a small Radius.

- Automatic steps run when the visitor changes cells. To trigger them yourself, disable Auto Step and call `effects.Step(cell)`.
- Call `effects.Hit(cell, 1)` on impact. `effects.Repair(cell)` clears damage before destruction. A broken tile is removed at runtime. Listen to `Stepped` and `Broken` to integrate your own save system.
- Implement `Tilekin.ITerrainVisitor.OnSurface(float movement, float damage, bool climbing, bool ice)` on the visitor for gameplay. The controller decides how to apply the movement factor, damage, ice and ladder input. Assign the brush on a map that uses these rules. Use a separate Tilemap when you need a different physics material or one-way setting.
- Large stamps can cross tile boundaries. They are evaluated on a regularly spaced grid at runtime. Prop placement is baked into the generated Sample prefab. Use top-only placement to reserve a clear cell above the prop.
- The lighting outputs are matching PNG sheets. Height and occlusion are estimates from image brightness. Configure a compatible 2D shader or secondary textures in Unity to use them. Glints are a separate lightweight visual effect. No render pipeline is changed.

## Update existing art

Choose the **Brush** asset from an existing Advanced set, then **Check match**. Keep Rule Tile presence, tile size, pixels per unit, projection, Base, frame count and the set of moving pieces unchanged. Legacy sets from before 4.10 need a new build. Use **Update existing artwork** to replace the main PNG, design, brush, rules and fixed tile settings. This affects every reference to the selected set and asks before writing. The original sprite slots and asset IDs stay in place. A backup is saved in the project's UserSettings/Tilekin/Backups folder, with target.txt recording the original prefix.

Rebuild to change silhouette outlines, prefab structure, props, lighting sheets or transition materials. An update does not regenerate those assets. To restore a backup, close Unity, copy the backed-up files except target.txt back into their original folder, then reopen the project. **Live preview** draws the current Studio test map as a card in Scene view. It leaves the scene untouched.

## Eight expansions with ten additions each

Each row lists additional controls for its original feature group. The steps above explain how to use the underlying tools.

### 1. Custom artwork • Pixels, Details and Color

1. Propagate rotated copies to the other three orientations.
2. Transform a linked drawing in place with horizontal or vertical mirroring.
3. Convert opaque ink into a transparent cut.
4. Count the shapes affected by the active link.
5. Load an external PNG as a stencil.
6. Invert stencil coverage.
7. Expand a mask by one pixel.
8. Erode a mask by one pixel.
9. Adjust the matching tolerance for selective recoloring.
10. Swap source and destination inks.

### 2. Natural variation • Variations

1. Load a rare-detail weight distribution.
2. Equalize all interior weights.
3. Reverse rarity order.
4. Shuffle weight assignments while keeping the distribution.
5. Normalize weights to approximate percentages.
6. Hide unused slots.
7. Reseed placement independently of the artwork.
8. Arrange patches into diagonal bands.
9. Measure observed frequencies across 4,096 positions.
10. Count horizontal and vertical duplicates.

### 3. Intelligent terrain • Transitions

1. Start with five coastal materials and ten pair rules.
2. Capture a fill from the current design.
3. Replace a material from the pixel canvas without losing its pair rules.
4. Copy a transition treatment across every pair.
5. Switch between cardinal-only and diagonal sampling.
6. Swap the two sides of a preview.
7. Choose a third material for a junction test.
8. Rotate the junction preview.
9. Scrub a foam frame independently of playback.
10. Export the junction example as its own PNG.

### 4. Platformers • Shape and Physics

1. Mirror the two cliff-face colors.
2. Adjust how far the side coloring extends.
3. Generate an island layout directly from Shape.
4. Fine-tune rise in one-percent steps.
5. Change ladder rung spacing.
6. Pick a custom rail color.
7. Set permanent crack depth separately from damage.
8. Choose the number of hits before destruction.
9. Apply one collision override to all ten interior variants.
10. Reset every shape override without changing the default.

### 5. Animation • Animation and the original Pixels tab

1. Reverse a full sequence without rearranging its source artwork.
2. Offset the loop by a fixed number of ticks.
3. Add a shared rest in addition to the per-cell delay.
4. Limit the percentage of cells that animate independently of repeat chance.
5. Move an artwork layer horizontally or vertically.
6. Invert a motion mask.
7. Align the flow speed in one click.
8. Choose a previous or next onion skin.
9. Tune ghost opacity.
10. Duplicate the canvas into the next frame.

### 6. Environment • Atmosphere

1. Falling petals
2. Drifting leaves
3. Rising sparks
4. Water bubbles
5. Floating embers
6. Windblown pollen
7. Pulsing fireflies
8. Blowing sand
9. Falling ash
10. Rain splashes

Choose one ambient pattern at a time. Color and coverage are editable.

### 7. Creative workflow • Library and Pixels

1. Attach notes to a saved entry.
2. Search titles, categories and notes together.
3. Filter to favorites.
4. Retag existing entries.
5. Compare a selected tile instead of only the default tile.
6. Highlight changed pixels in pink at matching resolutions.
7. Export a library entry to a separate file.
8. Import an entry with validation.
9. Set a reproducible seed for a three-way suggestion roll.
10. Split an arbitrary grid into reusable components.

### 8. Unity export • Physics and Export

1. Height sheet
2. Occlusion sheet
3. Alpha sheet
4. Emission threshold
5. Top-only placement for prefabs
6. Deterministic prefab mirroring
7. A plain JSON settings sidecar
8. A compatibility check before updating
9. Local backups of the original artwork and asset files
10. Attach World Effects to an existing scene Tilemap from the editor

## Verification

Use **Tools → Tilekin → Diagnostics → Verify Workshop export** in a test project to build sample assets, test a junction, validate an in-place update and inspect a traced platform. It creates a new folder under Assets. The main verification command covers the original Studio export separately. The source tests and Unity checks cover representative combinations. They do not individually test every interaction or game controller.
