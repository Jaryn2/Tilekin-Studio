"""Extra checks run by IntegrationCheck only in a disposable Unity project."""
import asyncio
import base64
from concurrent.futures import ThreadPoolExecutor
import http.client
import json
import os
from pathlib import Path
import sys
import time
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client


def exercise(config, request, signal, original, stage):
    root = "/tilesets/" + original
    env = config["env"]
    port = int(env["TILEKIN_PORT"])

    # An interrupted body must not stall a different client or create a copy.
    slow = http.client.HTTPConnection("127.0.0.1", port, timeout=10)
    slow.putrequest("POST", "/tilesets/generate")
    slow.putheader("Content-Type", "application/json")
    slow.putheader("Content-Length", "24")
    slow.putheader("Authorization", "Bearer "+env["TILEKIN_TOKEN"])
    slow.endheaders(b'{')
    try:
        time.sleep(.1)
        start = time.monotonic()
        assert request("GET", "/catalog", 200)["suggestions"]
        assert time.monotonic()-start < 3, "A second client stalled behind the first"
    finally:
        slow.close()
    request("GET", "/catalog", 400, {"unused": 1})
    request("POST", "/tilesets/generate", 415, {}, {"Content-Type": "text/plain"})
    request("POST", root+"/variants", 400, {"mode":"seasons","count":0})
    request("POST", root+"/preview", 400, {"frame":4})
    request("POST", "/tilesets/generate", 400, {"wall":"unknown"})

    async def reader():
        server=StdioServerParameters(command=sys.executable,args=config["args"],env=env)
        async with stdio_client(server) as (r,w), ClientSession(r,w) as session:
            await session.initialize()
            for i in range(12):
                response=await session.call_tool("tilekin_inspect",{"id":original})
                assert not response.isError and json.loads(response.content[0].text)["id"]==original
    async def several():
        await asyncio.gather(*(reader() for _ in range(4)))
    asyncio.run(several())
    print("4 concurrent SDK clients passed, incomplete upload isolated")
    def read(i):
        if i%10==0:
            png=request("POST",root+"/preview",200,{"frame":i%4})["png"]
            return base64.b64decode(png)
        assert request("GET",root,200)["id"]==original
    count=int(os.environ.get("TILEKIN_READS","1200"))
    start=time.monotonic()
    with ThreadPoolExecutor(max_workers=8) as pool:
        images=set(pool.map(read,range(count)))
        assert len(images)>=2 and None in images
        def compete(i):
            c=http.client.HTTPConnection("127.0.0.1",port,timeout=20)
            c.request("POST",root+"/export","{}",{"Authorization":"Bearer "+env["TILEKIN_TOKEN"],"Content-Type":"application/json"})
            r=c.getresponse()
            r.read()
            c.close()
            return r.status
        assert sorted(pool.map(compete,range(8)))==[202]+[409]*7
    signal("decline","declined")
    print(count,"mixed requests in",round(time.monotonic()-start,2),"seconds, one export winner")
    copies=request("GET","/projects",200)["projects"]
    assert len(copies)==14
    last=request("POST","/tilesets/generate",200,{"name":"Canopy","kind":"Platformer","wall":"Roots","frames":3,"prompt":"static, animated water","starts":"random"})
    assert last["frames"]==3 and next(x for x in last["layers"] if x["name"]=="Wall")["option"]=="Roots"
    request("POST",root+"/variants",409,{"mode":"seasons"})
    request("POST","/tilesets/generate",409,{})
    assert len(request("GET","/projects",200)["projects"])==15
    assert request("POST",root+"/export",202,{})["status"]=="pending"
    for i in range(3):
        signal("restart","restarted")
        Path(stage+".restarted").unlink()
        new=json.loads(sys.stdin.readline())["mcpServers"]["tilekin"]["env"]
        assert int(new["TILEKIN_PORT"])==port
        request("GET","/projects",401)
        headers={"Authorization":"Bearer "+new["TILEKIN_TOKEN"]}
        assert not request("GET","/projects",200,headers=headers)["projects"]
        info=request("GET","/catalog",200,headers=headers)
        assert not info["suggestions"] and not info["exports"]
        request("GET",root,404,headers=headers)
    print("Copy cap, atomic variants, 3 same-port restarts, pending ticket and sharing reset passed")
