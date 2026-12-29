# Tilekin 8.1.0-rc.1 · API and AI workspace

This candidate is for Unity project testing. It keeps external access off by default. Open **Tools → Tilekin → AI Workspace** and try **Moonlit moss** with **Local cues**. For conversational edits select **Codex**. [Setup, data handling and API examples](package/Documentation~/Integrations.md)

## Test matrix

The test machine ran macOS on Apple silicon. Unity 6000.3.31f1 and 6000.7.1f1 ran separate disposable projects. No live user project or store listing was changed.

| Area | Observed behavior |
| --- | --- |
| C# API | Created, cloned and styled independent designs. Checked single PNG import, layer locks, seasonal edits and batch palette export. Each editor built 24 palettes covering four layouts and six sizes. |
| Repeated previews | Each editor rendered 120 preview PNGs. The live texture count returned to baseline. Managed memory changed by +4,096 bytes on 6.3 and 0 bytes on 6.7 after collection in the initial runs. These are short samples. |
| Local HTTP | Exercised all ten routes via MCP and checked HTTP error handling separately. Invalid credentials, browser origins, disabled permissions, invalid fields, oversized bodies, invalid frame numbers and unsupported content types were rejected. |
| Concurrency | Four simultaneous Python MCP SDK sessions each inspected a shared copy 12 times. A partial upload did not delay the other client. Eight concurrent HTTP workers sent 1,200 mixed requests per editor. Eight competing export requests produced one pending ticket and seven conflicts. |
| Recovery | Three restarts reused the port and rotated the token. Earlier copies became private, permissions reset and an old copy ID was inaccessible. Tested expiry by advancing the test deadline. Entering Play Mode revoked access. Leaving Play Mode did not reconnect. |
| Approval | A declined request created no folder. Approval produced a native palette. Client requests left the editor draft intact. Applying a copy and undoing restored the draft. Full sessions rejected an additional copy and a collection without partial additions. |
| Adapter | The standard-library adapter negotiated four protocol versions, handled missing IDs and invalid fields, recovered from two parse errors, and completed a live Python SDK handshake. All ten tools ran against Unity. |
| AI workspace | The signed-in Codex CLI generated Fern Hollow with organic walls, animated water, rules and varied playback. A second turn changed the surface and speed. Verified retained settings, export and cancellation. Ran in 6.7 from source and 6.3 from a Custom Package. |
| Interface | Tested the Create tab in a 380 × 410 utility window, error feedback, pinned action, follow-up, split comparison, thumbnail rendering and switching back to controls on both editors. Inspected dark, light, narrow and scaled renders on 6.7. |
| Core regression | The .NET generator suite reported 23,247 checks. The Classic suite passed 384 configurations and 256 masks. |

## Packaged builds

Both Package Manager archives passed all ten Unity checks covering launch, Studio tools, tutorials, compact lessons, release regressions, first-project setup, animation playback and repeated Play Mode transitions. Both Custom Packages passed clean import, sample verification and the live integration suite.

The 6.7 Package Manager build completed a further 12,000 mixed preview and inspection requests in 122.86 seconds with eight workers. This local run also included the approval race and reconnect checks. It is a short stress test, not a throughput guarantee.

In a separate 6.3 Package Manager project, Codex connected over MCP and generated Tideglass, a 16 px platformer using moss, vines, glowing mushrooms and animated water. It inspected and edited the proposal, previewed two frame indices, checked 32 edge pairs with zero mismatches and requested a palette. The test harness approved the specific pending ticket in Unity after the preview was reviewed. Codex confirmed the approved folder. The separate direct Codex feature uses a structured recipe through the CLI and does not require this API listener.

## Remaining coverage

Windows and Linux editors, Claude Desktop, Cursor, a screen reader, day-long memory behavior and real service outages have not been verified. A configured Codex CLI, model access and connectivity are required for direct prompts. Provider availability, visual style and exact replies can vary. The local interpreter is deterministic. Clients sharing a session also share permissions and visible versions. Reconnect explicitly after revocation. These tests are functional checks, not an independent security audit.

## Repeat locally

Use a fresh disposable project for each editor. The checks create assets and change test project settings. Start with `python3 build.py`, then run `python3 qa/run_unity.py /path/to/Unity` and `python3 qa/check_custom.py /path/to/Unity` from the repository. Each prints its test project path.

- Run `python3 qa/check_adapter.py` to verify protocol handling without credentials.
- Install the Python `mcp` package in an isolated environment for the SDK checks. Run `python3 qa/check_integrations.py /path/to/Unity /path/to/test-project --stress`. Choose a different `--port` for each concurrent editor. Set `TILEKIN_READS` to extend the default 1,200-request workload.
- Copy `qa/WorkspaceCheck.cs` to the test project's Assets/Editor directory. Use `-batchmode -projectPath /path/to/test-project -executeMethod WorkspaceCheck.Run` without `-quit`. It runs locally unless you set `TILEKIN_CODEX_TEST` to the absolute path of a signed-in Codex CLI. That opt-in sends synthetic test prompts and may consume account usage.
- For the interaction check use `qa/WorkspaceInteractionCheck.cs` with `WorkspaceInteractionCheck.Run` and set `TILEKIN_TEST_PORT` to a free loopback port. The scripts expect the fixture's `AllowTilekinQA` marker.
