# Integrations · Studio 8.1 RC1

Open **Tools → Tilekin → Integrations** in Unity. In Advanced choose Tools → Integrations or use More in a compact tab. Leave the connection off to use the local editor and C# API. Test previews in a copy of your project.

## AI Workspace

Choose **Tools → Tilekin → AI Workspace**. The **Create** tab opens in Local cues mode in a fresh session. On a narrow dock, switch between Controls and Preview. Scroll for examples, History and the export options. Preview a copy keeps the current draft intact.

1. Select **New tileset**, choose **Moonlit moss** and click **Preview a copy**. Local cues recognize short phrases for materials, colors, wall types, seasons, rule tiles and animation. They run without a network or model.
2. Choose **Selected version**, enter “winter, cooler” and preview again. Click **Split** to compare with the previous version. Use **History** to select another reference or reuse a prompt. Drag the frame slider to inspect motion.
3. Use **Compare variants** for three seed variations. Choose a thumbnail to preview it. **Check artwork** reports seam differences and playback suggestions.
4. **Apply to Advanced** checkpoints the draft and supports Undo. Save a version to keep an editable asset. **Export palette** creates a new folder after confirmation. Closing Studio or reloading scripts clears unsaved versions. The 16 slots include local, Codex and external client copies.

### Use Codex directly

Select **Codex** and use a signed-in Codex CLI. If prompted, choose the trusted codex binary or codex.exe, not a shell script. Setup remembers the chosen path in local Editor preferences. Check your sign-in with `codex login status` outside Unity. Tilekin does not request an API key.

Try “Create a 24 px platformer named Fern Hollow, purple moss on root walls, golden mushrooms and animated water. Use eight-neighbor rules, four frames at 6 fps, random starts and 12% speed variation.” Then choose Selected version and ask “Keep everything else. Set the surface to #50BAA0 and the speed to 8 fps.”

**Send to Codex** requires confirmation. The optional CLI receives the prompt, supported settings and a summary of your selected terrain including its title and layer colors. It uses your CLI account, settings, provider and usage limits. Do not include confidential information. This path needs no MCP session. Tilekin starts an ephemeral read-only CLI process in a temporary folder with shell, apps and plugins disabled. It accepts up to six structured terrain edits and never executes the returned text. Model replies can vary. Review the generated preview before keeping it.

Cancel to discard a pending response. Requests time out after two minutes. Check sign-in, CLI version and connectivity before retrying. An interrupted request may still count toward provider usage. Use Local cues to keep working offline. Choose **Connect** for another MCP client.

## First change

In Assist, click Forest, then Preview a copy. Switch between Before, After and Split. In a narrow tab switch between Controls and Preview. Before shows the current Advanced draft or starting example. After shows the selected copy. Try Check artwork to review opposite fill edges, colors, frame changes and a suggested tutorial. Opposite edges can differ intentionally.

Save copy creates an editable asset. Apply to Advanced checkpoints an existing draft and supports Unity Undo. Copies are temporary until saved or applied. A session can hold 16 copies. Remove old ones before creating a collection. Switching away from Integrations keeps copies in this Studio window. Recompiling scripts or closing the window can discard them.

## Local editing and matching

Short offline cues include darker, brighter, warmer, cooler, weathered, vivid, autumn, slower, random starts and animated water. Try “16 px platformer, purple grass, glowing mushrooms, animated water” with New set. These are keyword shortcuts. They can recognize only part of a sentence. Use an MCP assistant for natural language interpretation and review the result.

Use Match a single PNG for a square image up to 256 pixels. Tilekin samples six colors, chooses an edge treatment and generates connected shapes. Drop a saved Studio Design into Match project to copy its palette and art direction. Explore seed variations, four seasons or a coordinated set of ground, roads and ledges.

## Connect an AI client

1. In Connect choose a free local port and Start local session. Invisible until shared, your working files stay in Unity.
2. Enable Suggest edits to let the client generate new copies. Choose Share a copy of the current terrain to let it inspect a snapshot. Choose Request exports only when needed.
3. Install Python 3.9+ if needed. No Python packages are required for the adapter. Copy MCP config for clients using an mcpServers JSON object or Copy Codex configuration for TOML. Merge the Tilekin entry into the client's private settings. Restart or reconnect the client. Replace python3 or python with your absolute Python executable if necessary.
4. Ask your assistant to list Tilekin projects, inspect the shared copy, create a darker autumn alternative and show its preview. Select the new copy in Assist. Client edits always receive a new ID.
5. For exports choose Activity, inspect the requested copy and approve or decline. Approved sets get a new folder under Assets. Select the folder or open the palette from Activity. Ask the client to check the ticket.

The client supplies the AI model and may send shared information to a provider. Review its settings before sharing. Tilekin sends no project files to an AI service itself. It offers no arbitrary file reads, shell execution or remote approval route. Private local copies and scene-object references are excluded from client responses.

## Access and revocation

The session listens on 127.0.0.1. All clients with the same bearer token have the same permissions. Share a token only with trusted local software. The copied configuration includes a temporary secret. Keep it out of chat, logs, screenshots and repositories. A new session needs a new configuration.

Stop and revoke access disconnects all clients, clears tickets and makes the copies private. Sessions expire after 60 minutes and end when entering Play Mode, reloading assemblies or closing Studio. Already received copies cannot be recalled. Stop sharing one copy from Connect. Removing a copy also declines its pending export. Changing permissions takes effect on the next request.

## C# quick start

Place this code in an Editor folder in a Unity project with Tilekin installed. An assembly definition needs references to Tilekin.Editor and Tilekin.Runtime. Call the API on the Unity editor thread. C# code runs with normal Unity project access and can export directly.

```csharp
using Tilekin;
using Tilekin.Editor;
using UnityEditor;

public static class TerrainExample
{
    [MenuItem("Tools/Example/Build autumn platforms")]
    public static void Build()
    {
        var set = TerrainBuilder.Create(TerrainKind.Platformer)
            .Named("Forest").Size(32).Material("Grass")
            .Layer(PartType.Edge, p => p.width = 3)
            .Grade(-8, 10, 5).Rules(true, RuleLayout.EightNeighbors)
            .Animation(4, 6, true, 15).Seasonal(Season.Autumn);
        set.Validate();
        string folder = set.ExportPalette("Assets");
        UnityEngine.Debug.Log(folder);
    }
}
```

FromPng(path), FromTile(bitmap) and FromDesign(asset) create detached inputs. Fork and Seasonal return copies. Other editing methods change the builder. Style("Woodcut") applies an art direction. PreviewPng(frame) and SheetPng() return bytes. Generate() returns a StudioDesign you must save with AssetDatabase or destroy. Open() loads a copy in Studio. ExportBatch(sets, parent) validates the list first and creates separate folders under an existing Assets folder. Completed folders remain if a later export fails.

## Local REST and MCP reference

Use the address shown in Connect and send Authorization with Bearer followed by the session token on every request. Use application/json for bodies, fixed content length, maximum 8192 bytes, flat JSON objects and a local non-browser client. Run one request at a time while Unity is in Edit Mode. Empty requests may use {}. No server is started automatically.

| REST | MCP tool | Result |
| --- | --- | --- |
| GET /catalog | tilekin_catalog | Supported options and current permissions |
| GET /projects | tilekin_projects | Shared copies and IDs |
| POST /tilesets/generate | tilekin_generate | New proposal |
| GET /tilesets/{id} | tilekin_inspect | Settings and layers |
| PATCH /tilesets/{id} | tilekin_edit | New copy and ID |
| POST /tilesets/{id}/preview | tilekin_preview | Base64 PNG in png or an MCP image |
| POST /tilesets/{id}/variants | tilekin_variants | New copies |
| POST /tilesets/{id}/validate | tilekin_validate | Checks, six swatches, accent and lesson |
| POST /tilesets/{id}/export | tilekin_request_export | HTTP 202 with pending ticket |
| GET /requests/{id} | tilekin_request_status | pending, approved or declined |

For MCP, supply id as a tool argument wherever the route uses {id}. For REST, replace {id} in the path. Preview takes frame starting at zero. Variants takes mode seed with count 1–4, seasons for four copies, or biome for three coordinated designs.

## Request fields

Generate accepts kind Adventure, Roads, Platformer or Isometric and a zero-based biome index. Generate and edit both accept name, prompt, size, material, wall, style, season, decoration, seed, match, layer, color, opacity, brightness, saturation, contrast, rules, frames, fps, starts and variation. Read /catalog for names. Use a shared ID for match. Layer names select the first matching layer. Classic transfers retain Classic choices. Layer locks and protected values can prevent edits.

Use a supported pixel size, color such as #785AB2, opacity 0–100 and grade values −100 to 100. Seed is 0–999999. Rules accepts on, off, four or eight. Frames range from 1 to 16. Use 1 for static output. Set fps to 1–60, starts to random or sync and variation to a percentage from 0 to 20. Use structured fields for precise results.

## Python REST example

Set TILEKIN_TOKEN privately in your shell. Adjust the port to match Connect. Enable Suggest edits before running.

```python
import http.client, json, os

def send(method, path, data=None):
    connection = http.client.HTTPConnection("127.0.0.1", 48237, timeout=20)
    headers = {"Authorization": "Bearer " + os.environ["TILEKIN_TOKEN"],
               "Content-Type": "application/json"}
    connection.request(method, path, json.dumps(data) if data is not None else None, headers)
    response = connection.getresponse()
    result = json.loads(response.read())
    connection.close()
    if response.status >= 400:
        raise RuntimeError(result["error"])
    return result

proposal = send("POST", "/tilesets/generate",
                {"kind":"Platformer", "size":16, "season":"Autumn", "rules":"eight"})
print(send("POST", "/tilesets/" + proposal["id"] + "/validate", {}))
```

## Concurrent clients

The listener handles up to 12 in-flight HTTP requests. The editor processes terrain operations one at a time. Clients sharing a token also share visible versions, permissions and a single pending export. For overloaded requests, wait before retrying. If a connection drops after a write, inspect the list and Activity before repeating it. Restarting a session rotates its token and clears sharing. Reconnect explicitly with the new configuration.

Use `wall` for Studio wall materials from the catalog, such as Roots, Vines or Stone. The `material` field selects the surface. Style overlays can hide the underlying materials. Omit style for natural-looking terrain. Use integer percentages for variation, e.g. 12 for 12%.

## Troubleshooting

For 401, copy the current session credential again. For 403, check the permissions or use a non-browser client. For 404, list the current IDs. For 409, resolve the outstanding export or remove an unused copy. For 503, wait for Unity to finish compiling or close any modal window. If the package moved after an update, recopy the client configuration.

The adapter uses [MCP over stdio](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports) with [MCP tools](https://modelcontextprotocol.io/specification/2025-11-25/server/tools). See [Codex MCP configuration](https://developers.openai.com/codex/mcp/) for client setup.
