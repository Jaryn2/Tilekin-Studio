# Tilekin 7 implementation and acceptance plan

Keep Classic quick to use. Give Advanced a shared view of the active design, dedicated space for each visual task and a way back to the editor. Test user interactions in Unity and compare the resulting saved and exported data.

| Area | Scope delivered | Acceptance check |
| --- | --- | --- |
| 1. Pixels | Brush tools and shortcuts, zoom, pan, symmetry, selection handles, ink history and guarded edits | Paint across a border with Neighbors on, apply a single frame and reload. |
| 2. Timeline | Frame order, duration, blank and duplicate, onion skin, timing patch and GIF | Move a held frame, check the new order and decode an exported loop. |
| 3. Tiles | Generated gallery, seam hints, protected frames, variation comparison | Lock a moving tile and change the surrounding artwork. Check every frame. |
| 4. Layers | Drag order, nine blend modes, material presets, palette, reset and favorites | Move a regular layer and verify its blend after restoring a checkpoint. |
| 5. Map | Resizable test layouts, strokes, undo, JSON, overlays and comparison | Paint a large grid. Check the design sample stays unchanged until explicitly applied at 12 × 9. |
| 6. Rules | Interactive neighbors, priority order, map highlights, coverage and portable rules | Check 256 patterns and compare the winning rule with Unity palette painting. |
| 7. Export | Three previews, path templates, measured PNG size, palette choices and refresh with backup | Build a palette and refresh compatible artwork while retaining brush references. |
| 8. Projects | Recent assets, thumbnails, checkpoints, presets, session history and tutorial | Restore a checkpoint with edited artwork, layer settings and timing. |
| 9. Settings | Adjustable split, scale, theme, key bindings and beginner mode | Check navigation on narrow tabs and readability in the light workspace. |

The feature audit in the package describes coverage and limitations. Earlier Workshop milestones follow.

# Tilekin 5 implementation and acceptance plan

Every milestone builds on the same Advanced draft. Classic keeps its shorter workflow. No network service or AI is involved.

| Step | Work | Acceptance check |
| --- | --- | --- |
| 1. Workspace | Add twelve grouped tool pages, opt-in settings, compatibility defaults, undo and draft persistence. | Load old designs, transfer Classic and reopen a new draft. |
| 2. Construction | Author a center, four independent sides, four outer and four inner corners. Link artwork across matching masks. Add pixel locks, layer masks and painted texture stamps. | Paint once and inspect every affected connection. Check transparent cuts and unlinked tiles. |
| 3. Surface | Mix materials, replace one ink, tune clusters, outlines, shade levels and detail. Add ordered color adjustments, seam detection and repair. | Compare original and edited pixels, check seams and disabled output. |
| 4. Distribution | Set weights, rare fills, separated variants, clustered patches, tint and large spaced decorations. | Sample a large grid including negative coordinates. Check exclusions, reproducibility and palette paint. |
| 5. Transitions | Create a shared palette with individual material pair rules, animated foam and automatic multi-material junctions. | Paint three materials on one Tilemap and change a neighbor. |
| 6. Platforms | Edit ledge overhangs, roots, vines, undersides, end caps, left and right cliffs, thickness, islands, slopes, one-way platforms, ladders and damage stages. | Inspect platform presets, sample layout and per-shape physics. |
| 7. Motion | Mask movement, animate layers independently, add rests and probability, gusts, flow, contact triggers, onion skins and PNG sequence import. | Check held and reversed frames, a moving mask, imported order and playback. |
| 8. Environment | Optional weather, wetness, snow, ice, growth, spreading moss and corruption, wind, footprints, ripples, bending, damage, seasonal blending and emissive art. | Run a small playable example with interaction and inspect cleanup. |
| 9. Workflow | Save visual snapshots, compare, restore, favorite and categorize. Reuse groups and settings, roll selected fields, suggest variations, extract sheets and preserve manual edits. | Round-trip a sheet, compare a snapshot, restore a group and check locked layers. |
| 10. Unity delivery | Export silhouette and shape collisions, lighting maps, gameplay settings, audio, particles, prefabs, Tilemap layers, live preview and reference-preserving updates. Document, test, package and publish. | Check IDs and painted references before and after update, test Unity 6.7 and compile against 6.3. |
