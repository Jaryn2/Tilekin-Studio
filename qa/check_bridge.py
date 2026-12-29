"""Started by IntegrationCheck in a disposable Unity project. No credential files."""
import http.client
import json
import base64
import os
import subprocess
import sys
import time
from pathlib import Path

toml = base64.b64decode(sys.stdin.readline()).decode()
config = json.loads(sys.stdin.readline())["mcpServers"]["tilekin"]
if sys.version_info >= (3, 11):
    import tomllib
    assert tomllib.loads(toml)["mcp_servers"]["tilekin"] == config
env = config["env"]
port = int(env["TILEKIN_PORT"])
token = env["TILEKIN_TOKEN"]
stage = sys.argv[1]


def request(verb, path, expected, data=None, headers=None):
    c = http.client.HTTPConnection("127.0.0.1", port, timeout=30)
    h = {"Authorization": "Bearer "+token,"Content-Type":"application/json"}
    h.update(headers or {})
    c.request(verb,path,None if data is None else json.dumps(data),h)
    r = c.getresponse()
    body = r.read()
    c.close()
    assert r.status==expected,(verb,path,r.status,body[:128])
    return json.loads(body)


def signal(action, done):
    Path(stage+"."+done).unlink(missing_ok=True)
    Path(stage+"."+action).touch()
    until = time.monotonic()+30
    while not Path(stage+"."+done).exists():
        if time.monotonic()>until:
            raise TimeoutError(action)
        time.sleep(.05)


def rpc(method, params=None, notify=False):
    payload = {"jsonrpc":"2.0","method":method,"params":params or {}}
    if not notify:
        payload["id"] = 13
    client.stdin.write(json.dumps(payload)+"\n")
    client.stdin.flush()
    if notify:
        return
    result = json.loads(client.stdout.readline())
    assert result["id"]==13 and "result" in result,result
    return result["result"]


def call(tool, **args):
    result = rpc("tools/call",{"name":"tilekin_"+tool,"arguments":args})
    assert not result.get("isError"),result
    content = result["content"][0]
    if content["type"]=="image":
        return base64.b64decode(content["data"])
    return json.loads(content["text"])


request("GET","/projects",401,headers={"Authorization":"Bearer invalid"})
request("GET","/catalog",403,headers={"Origin":"https://example.com"})
request("POST","/tilesets/generate",403,{})
request("POST","/tilesets/generate",413,{"prompt":"x"*9000})
request("GET","/other",404)
assert request("GET","/projects",200)=={"projects":[]}
signal("permit","ready")
if os.environ.get("TILEKIN_SDK"):
    import asyncio
    from mcp import ClientSession, StdioServerParameters
    from mcp.client.stdio import stdio_client

    async def official_sdk():
        server=StdioServerParameters(command=sys.executable,args=config["args"],env=env)
        async with stdio_client(server) as (reader,writer):
            async with ClientSession(reader,writer) as sdk:
                await sdk.initialize()
                assert len((await sdk.list_tools()).tools)==10
                info=await sdk.call_tool("tilekin_catalog",{})
                assert not info.isError and "biomes" in info.content[0].text
    asyncio.run(official_sdk())
    print("Official Python MCP SDK connected")

with subprocess.Popen([sys.executable,*config["args"]],stdin=subprocess.PIPE,stdout=subprocess.PIPE,
                      text=True,env={**os.environ,**env}) as client:
    try:
        assert "tools" in rpc("initialize",{"protocolVersion":"2025-11-25"})["capabilities"]
        rpc("notifications/initialized",notify=True)
        assert len(rpc("tools/list")["tools"])==10
        assert "Grass" in call("catalog")["materials"]
        assert not call("projects")["projects"]
        client.stdin.write(json.dumps({"jsonrpc":"2.0","id":14,"method":"tools/call",
            "params":{"name":"tilekin_generate","arguments":{"variation":0.12}}})+"\n")
        client.stdin.flush()
        rejected = json.loads(client.stdout.readline())["error"]
        assert rejected["code"] == -32602 and "variation" in rejected["message"] and "12%" in rejected["message"]
        original = call("generate",kind="Platformer",size=24,material="Grass",name="Client terrain",
                        prompt="glowing mushrooms, animated water",rules="eight",frames=4,variation=15,starts="random",decoration="Mushroom")
        id = original["id"]
        assert original["kind"]=="Platformer" and original["variation"]==15
        assert original["frames"]==4 and next(l for l in original["layers"] if l["name"]=="Base")["visible"]
        edited = call("edit",id=id,prompt="darker and cooler",layer="Surface",color="#724CB3")
        assert edited["id"]!=id and original==call("inspect",id=id)
        assert next(l for l in edited["layers"] if l["name"]=="Surface")["color"]=="#724CB3"
        assert call("preview",id=edited["id"],frame=1).startswith(b"\x89PNG")
        review = call("validate",id=id)
        assert review["comparedPairs"]==48 and len(review["palette"])==6 and review["lesson"]
        for mode, n in [("seasons",4),("seed",3),("biome",3)]:
            choices=call("variants",id=id,mode=mode)["projects"]
            assert len(choices)==n and len({item["id"] for item in choices})==n
        assert len(call("projects")["projects"])==12
        request("POST","/tilesets/generate",400,{"size":17})
        request("PATCH","/tilesets/"+id,400,{"name":"x","color":"bad"})
        request("POST","/tilesets/generate",400,{"name":None})
        request("POST","/tilesets/generate",400,{"brightness":200})
        request("POST","/tilesets/generate",400,{"material":"Unknown"})
        request("POST","/tilesets/generate",400,{"unexpected":"bad"})
        cue=call("generate",prompt="16 px platformer, purple grass, glowing mushrooms, animated water")
        assert cue["kind"]=="Platformer" and cue["frames"]>=4
        assert next(l for l in cue["layers"] if l["name"]=="Surface")["color"]=="#8864C8"
        assert call("generate",match=edited["id"],kind="Roads")["kind"]=="Roads"
        before=set(Path("Assets").iterdir())
        for action in ("decline","approve"):
            ticket=call("request_export",id=id)
            assert ticket["status"]=="pending" and set(Path("Assets").iterdir())==before
            request("POST","/tilesets/"+id+"/export",409,{})
            signal(action,action+"d")
            state=call("request_status",id=ticket["id"])
            assert state["status"]==action+"d"
            if action=="approve":
                folder=Path(state["folder"])
                assert (folder/(folder.name+" Palette.prefab")).exists()
            else:
                assert set(Path("Assets").iterdir())==before
        if os.environ.get("TILEKIN_STRESS"):
            import runpy
            runpy.run_path(str(Path(__file__).with_name("stress_bridge.py")))["exercise"](config,request,signal,id,stage)
        print("REST guards and all ten MCP tools passed")
    finally:
        client.stdin.close()
