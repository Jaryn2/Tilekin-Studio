# Troubleshooting

## My palette does not connect

Unity Standard intentionally creates fixed pieces. Choose Tilekin Native in a new folder and paint with the connected brush or Rule Tile. Painting a fixed corner places just that corner. If an existing palette has the wrong grid type, create a new palette.

## Why does my water stay still?

Check the Timeline and choose a piece with changing pixels. Check that the Tilemap animation frame rate is positive. Turn off Bake static tiles and install Tilemap Extras for moving Standard tiles. Random starts and per-tile speed variation require Native.

## How do I fix transparent seams?

Inspect the full tile under Quality check. Use point sampling, avoid lossy texture compression and disable mipmaps for a pixel-art sheet. Add spacing for external atlases. Preserve intentional transparent corners. Wrap and Neighbors help align a repeating source.

## Why did my drawing disappear from export?

A scratch drawing stays independent until you apply it. Return to Pixels and apply the correct frame. Check whether a frozen piece, mask or hidden layer covers your work. Save a portable copy before editing large imports.

## How do I update or recover an old project?

Back up your project with .meta files and UserSettings/Tilekin. Update through the original installation method. Do not install a second copy. Studio reads the existing version 1 workspace, validates older defaults and tries previous recovery copies if the current one is damaged. Save a new asset before replacing an old one. Use Projects → History to review older drafts.

## Can I remove the editor?

Save your scenes. Choose Project safety → Scan project dependencies. Inspect each listed scene, prefab or design. Search your own scripts for Tilekin references. Create Standard copies and replace existing references in a duplicate project first. The exported copies do not rewrite scenes. Save portable projects and original assets elsewhere before removing dependent content. Remove a Package Manager install in Package Manager. For an Assets install, remove only the imported tool folder after backing up. Reopen and test the copy before replacing your working project.

## Which export should I pick?

Native retains brushes and effects and requires Tilekin. Standard keeps fixed pieces and optionally uses Unity Tilemap Extras for motion. Standard static uses core Tilemap only. PNG contains pixels only. Tiled, Godot and Aseprite do not receive Unity scripts. Keep the PNG, .meta files, tiles and prefabs together when transferring a Unity set.

## How do I improve performance?

Use Settings → Preview budget → Economy and pause motion. Reduce the frame count or work at 16 px before testing a final 64 px copy. Clear the preview cache if the editor is under memory pressure. Project safety can time a local 64 px test. Results depend on the material, processor and Editor version.

## What should I include in a bug report?

Open Help → Review diagnostics. Remove private details, then copy the reviewed text. Include the exact action, expected result, actual result and a minimal reproduction. Do not upload paid art, customer projects, credentials or private files. Use the Tilekin Guide issue tracker.

## What connects to the internet?

Generating, saving and checking your artwork are local. The optional Check for updates action uses GitHub’s public Releases API. It sends an HTTPS request with a Tilekin user agent, without artwork or project files. No API key or paid account is needed. GitHub rate limits and terms apply. Opening documentation links or requesting a Git update is a separate action.
