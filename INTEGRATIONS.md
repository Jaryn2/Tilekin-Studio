# Tilekin 8.1 preview · 50 features and verification guide

The five areas share one editor API. Each numbered item describes an observable behavior for testing. RC1 stays available on its original tag.

## 1. C# editor API

1. Start a named terrain from a biome and game type.
2. Choose a supported pixel size and surface family.
3. Generate connected tiles from one bitmap or PNG.
4. Grade the whole set or edit an unlocked layer.
5. Enable rules and choose four or eight neighbors.
6. Set motion, randomized starts and speed spread.
7. Apply named art directions and seasonal lighting.
8. Produce a map preview and a full sheet in memory.
9. Validate and create an editable design, or open it in Studio.
10. Export native palettes and batch multiple sets to separate folders.

## 2. MCP tools

1. Discover the available terrain, materials and styles.
2. List only the working copies in this session.
3. Generate a new editable candidate.
4. Inspect its settings and layers.
5. Propose changes to a specific version.
6. See a rendered image in the client.
7. Request named alternatives without replacing the original.
8. Review artwork checks and suggested fixes.
9. Ask for an export and wait for a human decision.
10. Check a request's outcome by ID.

## 3. Assisted editing

1. Extract a six-color ramp and border suggestion from one tile.
2. Interpret common editing phrases offline and accept structured edits from an AI client.
3. Explore reproducible alternatives with distinct seeds.
4. Suggest matching and complementary swatches.
5. Flag unequal opposite edges of the fill tile with a measured count.
6. Recommend motion timing and detect identical frames.
7. Create a coordinated biome with ground, path and ledge designs.
8. Match the look of a shared project without sending its file or object links.
9. Explain likely issues with rules, palettes and playback.
10. Route a user to a relevant in-app lesson.

## 4. Local REST API

1. Bind only to IPv4 loopback on explicit start.
2. Issue a fresh bearer credential per session.
3. Reject browser origins and unrecognized hosts.
4. Bound requests and run Unity work on its editor thread.
5. GET /projects and GET /catalog.
6. POST /tilesets/generate and GET /tilesets/{id}.
7. PATCH /tilesets/{id} into a separate copy.
8. POST /tilesets/{id}/preview and /variants.
9. POST /tilesets/{id}/validate.
10. POST /tilesets/{id}/export and GET /requests/{id}.

## 5. Studio integrations

1. Open Integrations from Unity or the studio tools menu.
2. Use responsive preview and controls in compact tabs.
3. Start offline with example prompts and a working copy.
4. Compare before and after using the same layout.
5. Apply with Undo and a history checkpoint.
6. Share a copy explicitly or remove a proposal.
7. Set independent edit and export-request permissions.
8. Copy client configuration and view API help.
9. Approve or decline a specific export inside Unity.
10. Inspect session activity and stop the connection with one action.

## How to try the preview

Follow [the integrations guide](package/Documentation~/Integrations.md) for C#, REST and MCP setup. Choose Tools → Tilekin → Integrations to start with local suggestions. Use a test project. The RC1 release remains on its original tag.

## Verification coverage

- The compact UI runner clicks the Forest shortcut, previews the proposed platformer, selects Split, reviews artwork, switches tabs, applies the copy and checks Undo. This passed at 380 × 410 in Unity 6000.3.31f1 and 6000.7.1f1 on macOS.
- In both custom installations, the integration runner created independent seasonal sets, imported a PNG, checked protected layers and generated two native palettes. The client test parsed JSON and Codex TOML, connected with the Python MCP SDK and called all ten tool routes over stdio. It checked the preview PNG signature, ten variations across three modes and the appearance of a generated platformer.
- Permission checks covered a missing valid token, browser-origin rejection, oversized or malformed settings, private-copy isolation, disabled edits, duplicate export requests, a declined export with no new files, and an approved export with its own palette. The test simulates a local approval by invoking the editor decision handler. It checks that the live draft is unchanged until Apply and that Undo restores it.
- This is a developer preview. The short-cue interpreter is deterministic and runs locally. Free-form AI requests require an MCP client and its model. The checks do not certify third-party chat clients, Windows Unity Editor behavior, screen readers or a security review.

## Repeat the checks

Run python3 build.py. For a new test project run python3 qa/check_custom.py "$UNITY_EDITOR" or python3 qa/run_unity.py "$UNITY_EDITOR". Use the printed disposable project path for TEST_PROJECT. Never run these checks on a working project.

```sh
python3 qa/check_integrations.py "$UNITY_EDITOR" "$TEST_PROJECT"
```

The adapter itself needs only Python 3.9 or newer. The optional --sdk test uses an environment with the Python mcp package installed. Python 3.11 or newer also checks the generated TOML. For the compact click test copy qa/AssistCheck.cs to the marked project's Assets/Editor directory, then run the Editor in batch mode with -executeMethod AssistCheck.Run and no -quit flag.
