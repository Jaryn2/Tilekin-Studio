"""Run against a disposable project created by run_unity.py or check_custom.py."""
import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys


def test(editor, root, port, sdk=False, stress=False):
    if not (root/"AllowTilekinQA").is_file():
        raise ValueError("Use a marked, disposable test project.")
    qa = Path(__file__).resolve().parent
    folder = root/"Assets/Editor"
    folder.mkdir(parents=True,exist_ok=True)
    shutil.copy2(qa/"IntegrationCheck.cs",folder)
    env = dict(os.environ,TILEKIN_PYTHON=sys.executable,TILEKIN_CHECK=str(qa/"check_bridge.py"),
               TILEKIN_TEST_PORT=str(port),TILEKIN_SDK="1" if sdk or stress else "", TILEKIN_STRESS="1" if stress else "")
    log = root/"IntegrationCheck.log"
    print("Checking integrations in",root,flush=True)
    subprocess.run([str(editor),"-batchmode","-projectPath",str(root),"-executeMethod",
                    "IntegrationCheck.Run","-logFile",str(log)],check=True,env=env,timeout=600)
    output = log.read_text(errors="replace")
    if "INTEGRATIONS PASSED" not in output or re.search(r"error CS\d+|Exception:|GUI Error:|Assertion failed|FAILED ",output):
        raise RuntimeError(f"Review {log}")
    print("Passed integrations",root,flush=True)


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("editor",type=Path)
    parser.add_argument("project",type=Path)
    parser.add_argument("--port",type=int,default=48581)
    parser.add_argument("--sdk",action="store_true")
    parser.add_argument("--stress",action="store_true",help="Batch exports and concurrent clients (requires Python mcp)")
    args=parser.parse_args()
    test(args.editor.resolve(),args.project.resolve(),args.port,args.sdk,args.stress)
