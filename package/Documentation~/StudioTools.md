# Studio tools

Start at **Tools → Tilekin → Studio**. In **Advanced**, open **Tools**. On a narrow tab look under **More**. Choose **Editor** to go back. If you started in Classic, use **Continue in Advanced** to bring a copy across.

For a first test, save a checkpoint in **Projects**. Compare a corner in **Tiles**, draw a highlight on it, then paint a bend in **Map**. Use **Timeline → Find a moving tile** to check the water. Finish in **Export** to get a brush you can paint with in Unity.

## 1. Draw directly on a tile

In **Tiles**, click an unlocked piece to open **Pixels**. Scroll to zoom. Pan with Alt-drag or the middle mouse button. Choose **Fit** to recenter. Turn on **Neighbors** to check how the artwork repeats while you draw. A brush outline shows the footprint before you paint.

The initial keyboard shortcuts are B for pencil, E for erase, G for fill, R for replace, I for pick, S for select, M for move and T for stamp. Right-click the canvas to sample ink. Keep a color with **Favorite ink** or pick it again from the recent colors. Try the X and Y mirrors for symmetric edges or four-way rotation for a flower.

Draw a selection and drag its corners to resize it. Use Move inside the selection to reposition it. For animation, show the previous frame, the next frame or both as tinted guides. Adjust their opacity to keep the active drawing clear.

The canvas holds a working copy. Watch for the unapplied indicator and the prompt before replacing the canvas. **Apply pixels** updates the selected frame. Check **Every frame** only if you want the same art throughout the loop. **Save copy to design** keeps a reusable component. Save the design asset to keep your changes with the project.

## 2. Shape a loop in Timeline

Choose **Find a moving tile** if the current piece looks still. Drag thumbnails to rearrange artwork and timing together. Drag the bar below a frame to hold it for 1–8 ticks. At 5 FPS a two-tick hold lasts 0.4 seconds. Duplicate a frame before editing a small detail, insert a blank for an empty pose, or delete a frame. The timeline holds up to 16 frames.

Frame order and duration affect the whole set. A blank clears unlocked tiles in the new frame. **Edit frame** takes you to Pixels. **Reset generated timing** returns to generated order and timing. Save a checkpoint first if you want to try multiple cuts.

Use **Preview speed** to inspect motion. Set **Export FPS** for Unity. Try **Random starts** with **Speed variation ±%** at 8 in the **4 × 4 timing test**. Disable both for a synchronized loop. **Export selected tile as GIF** saves one tile at its native resolution with the playback order and holds. GIF uses binary transparency and rounds durations to hundredths of a second. Frames above 255 opaque colors use a reduced palette.

## 3. Compare variations and protect hand edits

**Tiles** displays 64 pieces. The first 47 cover connections, nine more offer alternate fills and the last eight are bases. E marks edited cells. Right-click for actions such as locking or restoring generated art. **Lock frames** freezes the final appearance of every frame of that piece, including grading. L marks a lock. Unlock it before drawing or to let future changes through.

An exclamation mark suggests a seam. This checks opposite edges on the current frame of square fills and bases. Texture can trigger a warning intentionally. Inspect transitions in Map as well. Isometric tiles skip this check.

Select an edge or a corner and move the split to compare a variation on the left with the current art on the right. One-tile sources offer Grass, Stone and Foam. Generated designs offer Fine, Rough and Bold. **Roll again** explores another result. **Apply variation** takes a checkpoint and changes the design while preserving protected work.

## 4. Mix layers and reuse materials

In **Editor → Layers**, drag a layer thumbnail onto another row to change draw order. Keep important layers locked while trying **Shuffle unlocked**. Classic source layers keep their original order.

On regular paint layers, try Multiply for shadows or Screen for highlights. Other choices are Normal, Overlay, Soft Light, Add, Difference, Darken and Lighten. Classic source layers and corner controls have their own rendering paths. Expand the palette to edit colors. **Copy settings** and **Paste settings** work between matching layer types. Use **Save material** and **Load material** for later projects in this workspace.

On supported sliders, toggles and lists the reset arrow returns to the value seen when that control first appeared in this session. Right-click a Workshop setting to add it to favorites. The star menu takes you back to it.

## 5. Paint a separate test map

**Map** starts with a copy of the sample. Resize the grid from 3 to 48 cells on either axis. Use Brush, Line, Rectangle or Fill. Right-drag to erase. Try **Undo stroke**, scroll to zoom and Alt-drag to pan. Turn on the grid, change the background, or show the walking figure and collider outlines to judge scale. The square test grid also displays isometric artwork. Check the final projection and physics in your Unity scene.

Choose **Capture comparison**, change your design in Editor, then reopen Map to see the original on the left. **Save layout** and **Load layout** store the grid as JSON independently of the artwork. **Read sample** reloads the saved layout. Only **Apply 12 × 9 sample** writes a test layout back to the design, and requires that exact size.

## 6. Test Rule Tile priorities

Open **Rules** and click the neighbors around the center tile. Paint a similar shape in the test map. Drag a more specific custom rule above a broad rule because the first match wins. The coverage check examines all 256 neighbor patterns. **Inspect overlap** cycles through competing matches. **Inspect gap** shows cases that use the fallback. **Highlight on map** helps locate affected shapes.

Use **Save rules** and **Load rules** for reusable JSON. Leave **Include Rule Tile** enabled in Export to get the third slot of the palette’s top row. Paint with that same slot throughout a connected region. Disable it to keep the regular connected brush and individual tiles without the extra Rule Tile.

## 7. Preview the Unity export

Open **Export** and check the sheet, palette and sample before creating files. Compare Hollow and Compact layouts. Check the dimensions and raw RGBA size. **Measure PNG size** encodes the current sheet to estimate download size. Check again after editing. The PNG size excludes the other Unity assets.

Choose a folder inside Assets and an optional subfolder. Use **{name}-{view}-{size}** for consistent names or add **{date}** for dated copies. The tool remembers your last choices. Review the warnings. Use **Build Unity set** for a fresh set, **Append to palette** for an existing compatible palette or **Save PNG** for artwork alone. Use the completion buttons to find the folder, palette, brush, sample and sheet.

For compatible changes choose the existing brush and **Re-export artwork with backup**. This keeps references from already painted cells. It can overwrite edits made directly to generated assets, including rules. Build a fresh set for structural changes such as adding or removing the Rule Tile.

## 8. Recover a design and keep alternatives

Open **Home → Projects** or **Tools → Projects**. Recent lists saved assets by modification time. Use thumbnails, favorites and Duplicate to find or branch a design. **History** includes checkpoints and the previous autosave. **Presets** stores reusable starting points. **Undo** shows up to 25 recent session states recorded after editing pauses.

Choose **Save checkpoint** with a descriptive name before experimenting. Restoring archives your current design. Local drafts and checkpoints live under UserSettings/Tilekin on this machine. Use **Save** for a permanent Unity asset or **File → Share JSON** to transfer the design. Classic keeps its own draft. Choose **Tutorials → Your first tileset** on Home and follow the highlighted controls. To practice on your current design, skip the first step.

## 9. Set up your workspace

Drag the divider in a wide Advanced tab to give your artwork more room. Use **Maximize** to focus within the tab. **Settings** lets you adjust the accent and interface scale from 80% to 150%, switch to a light workspace and change shortcuts. Unity’s native fields keep the Editor skin. **Beginner mode** opens Guided when you choose Advanced from Home. You can still select Advanced from Guided.

Choose a binding and press its replacement. Escape cancels. Reusing a key swaps bindings. The initial shortcuts include F for focus and Space for playback. Hover over controls for hints. Use **Restore interface defaults** to reset your workspace preferences.
