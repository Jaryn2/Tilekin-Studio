# Tilekin Studio 8.0.0-rc.1

**Ready for public testing.** This is a prerelease. Test upgrades in a copy of your project. Use the installer that matches your Unity version and keep a backup of the previous build.

## A five-minute first project

1. Open **Tools → Tilekin → Studio** and choose **New project** above the workspace cards.
2. Select **Platformer → Customize → Review**, then **Create and guide my export**. On short tabs, scroll the options. The buttons at the bottom stay in place.
3. Choose **Unity set → Tilekin Native** and keep Rule Tiles enabled. Follow the assistant through **Build Unity set**. Open the palette, select a Tilemap in Unity and draw a platform with the first brush. Erase a middle tile to check the new edges.
4. For motion, try the moving piece in the top row of an animated water set. If the Scene view is still, enable **Tools → Tilekin → Preview animations in Scene**. Play Mode runs independently. Use a positive Tilemap animation rate.
5. In Advanced, save a checkpoint. On a narrow tab, use **More**. Try a practice lesson, resume it and restore your earlier set. Save a portable project if you need to keep unfinished pixels.

Report problems at [Tilekin Guide](https://github.com/Jaryn2/Tilekin-Guide/issues). Include Unity version, operating system, installation method, exact steps and the first Console error. Review diagnostics before sharing project information.

## Verification on macOS

Both Unity **6000.3.31f1** and **6000.7.1f1** passed the following checks unless a row specifies one editor.

| Area | What was verified |
| --- | --- |
| Installation | Installed each release tarball into a fresh project. Imported each custom package separately with its dependencies and built a sample. |
| First project | Clicked the compact Home, setup and export controls in a 380 × 410 dock with 150% zoom requested. Used Back and Next and checked the exported platformer brush and its Rule Tile. |
| Editing | Classic and Advanced exports, repeat transfers without losing edits, generated edges, portable artwork, detached canvas, design comparisons, style transfer, protected values and variations. |
| Workshop | 1,092 preview cases per editor. Checked layer output, lighting, effects, transitions, slopes, one-way platforms and painted references after updating. |
| Learning | Clicked introductory, drawing, motion and rule lessons and restored the starting draft. Ran 77 additional feature steps at both wide and compact sizes in each editor. |
| Rules | All 256 neighbor masks in eight-neighbor, four-side and custom layouts. Checked still and moving output, collision overrides, disabled rules and in-place refresh. |
| Animation | Rendered 72 positions across brush, Rule Tile and animated piece rows in Play Mode. Verified varied starts and frame changes. With Scene previews enabled in the test process, measured synchronized and varied speeds before saving, after saving and after reopening. Preview flags stayed out of the scene file. |
| Recovery | Exercised corrupt autosave fallback, rotation, checkpoints, tutorial restoration and canceled export cleanup. Compared the restored native PNG byte for byte. The corruption test intentionally causes a recovery warning. |
| Palette | Created and appended to palettes. Rejected invalid destinations before creating folders. Unity Standard sample fill matched the uniform setting. |
| No Tilekin runtime | In a separate 6000.7 project with Unity dependencies only, loaded two Standard palettes and two samples, including animated and baked output. Checked sprite references. |
| External formats | For each editor, compared 256 individual PNGs to their atlas, validated Tiled frame indices, Godot tile entries, GIF timing and six Aseprite cels against the source frames. These are file checks. |
| Worlds | Built and opened ten scenes. Imported the optional Worlds archives into the custom installations. Entered Play Mode three times with Domain Reload off in both install formats. |
| Existing projects | Ran recovery, movement, jump, generation and exchange checks in existing test projects, including a 6000.7 project using URP 2D. |
| Stress | Generated 16 sheets at 64 px per tile, about six seconds per run on this machine. These timings are observations from concurrent test runs. |
| Layout | Captured 167 views in a 6000.7 test copy at four tab sizes across light and dark themes. Inspected selected screens before and after changes. |

## What changed after testing

The initial candidate suite reproduced ten failures. The corrected build passed all 19 targeted checks, including four added for zoom and release ordering.

- New projects and Classic transfers clear links to unrelated scene objects. Returning from a resumed lesson keeps the original recovery point.
- Checkpoints clear old library filters. Empty searches offer a way to reset filters.
- Loading a PNG preset leaves brush rules alone. Invalid palette paths no longer leave orphan folders. Uniform Standard samples match the preview.
- Release checks order betas, release candidates and stable builds correctly.
- New project is visible earlier. Compact tabs open setup on its controls. The requested zoom returns as the tab grows. More includes portable files, tutorials and the export assistant.

## Remaining release checks

Run a Windows Unity Editor session, run the official Asset Store validation on the submission package, check external files in their native apps, and observe an independent first-time user. Native file pickers, every keyboard or assistive technology combination and every combination of settings have not been exercised. No marketplace submission is included.

## Repeat the automated checks

Use disposable projects only. From the repository root, run the following with Python 3 and your editor executable. The runners print the project paths and leave logs there. The optional file check needs Pillow.

```sh
python3 build.py
python3 qa/run_unity.py "$UNITY_EDITOR"
python3 qa/check_custom.py "$UNITY_EDITOR"
python3 qa/check_exchange.py "$TEST_PROJECT"/Exchange*
```

The standalone check uses a separate project containing the two generated Standard folders and their metadata, the Unity dependencies and qa/StandaloneCheck.cs under Assets/Editor. Run StandaloneCheck.Run there without installing Tilekin.
