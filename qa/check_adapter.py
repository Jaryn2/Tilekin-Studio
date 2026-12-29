"""Exercise the shipped stdio adapter without a running editor or credentials."""
import json
from pathlib import Path
import subprocess
import sys

root = Path(__file__).resolve().parents[1] / "package"
version = json.loads((root / "package.json").read_text())["version"]
adapter = root / "Editor" / "TilekinMcp.py.txt"
with subprocess.Popen([sys.executable, "-I", str(adapter)], stdin=subprocess.PIPE,
                      stdout=subprocess.PIPE, text=True, env={}) as process:
    seq=0
    def send(method,params=None,code=None):
        global seq
        seq+=1
        msg={"jsonrpc":"2.0","id":seq,"method":method,"params":params or {}}
        process.stdin.write(json.dumps(msg)+"\n")
        process.stdin.flush()
        obj=json.loads(process.stdout.readline())
        assert obj["id"]==seq
        if code:
            assert obj["error"]["code"]==code, obj
            return obj["error"]["message"]
        return obj["result"]

    for protocol in ("2024-11-05","2025-03-26","2025-06-18","2025-11-25"):
        result=send("initialize",{"protocolVersion":protocol})
        assert result["protocolVersion"]==protocol
        assert result["serverInfo"]["version"]==version
    assert send("initialize", {"protocolVersion":"unknown"})["protocolVersion"]=="2025-11-25"
    process.stdin.write('{"jsonrpc":"2.0","method":"notifications/initialized"}\n')
    assert send("ping")=={}
    tools=send("tools/list")["tools"]
    assert len({tool["name"] for tool in tools})==10
    for tool in tools:
        schema=tool["inputSchema"]
        assert not schema["additionalProperties"]
        if "id" in schema["required"]:
            assert "id" in send("tools/call", {"name":tool["name"],"arguments":{}}, -32602)
    for field,value in [("variation",.12),("frames",True),("fps",61),("rules","six"),
                        ("size",20),("seed",-1),("color","#BAD"),("name","x"*65)]:
        message=send("tools/call",{"name":"tilekin_generate","arguments":{field:value}},-32602)
        assert message.startswith(field+":"),message
    send("unknown",code=-32601)
    send("tools/call",{"name":"tilekin_projects"},-32602)
    for raw in ['{"x":1,"x":2}', 'not JSON']:
        process.stdin.write(raw+"\n")
        process.stdin.flush()
        assert json.loads(process.stdout.readline())["error"]["code"]==-32700
        assert send("ping")=={}
    process.stdin.close()
    assert process.wait(timeout=5)==0
    print("Adapter passed", seq, "RPC replies, 4 protocol versions and 2 parse recoveries")
