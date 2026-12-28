"""Load a custom installer into a fresh Unity 6 project with its declared dependencies."""
import json
from pathlib import Path
import re
import subprocess
import sys
import tarfile
import tempfile

def test(executable):
    editor = Path(executable).resolve()
    output = subprocess.check_output([str(editor), "-version"], text=True, timeout=120)
    version = re.search(r"6000\.[37]\.\d+[a-z]\d+", output).group(0)
    line = version.rsplit(".", 1)[0]
    root = Path(__file__).resolve().parents[1]
    config = json.loads((root / "package/package.json").read_text(encoding="utf-8"))
    stem = config["version"] + "-" + line
    folder = root / "dist" / line
    with tarfile.open(folder / (config["name"] + "-" + stem + ".tgz")) as package:
        deps = json.load(package.extractfile("package/package.json"))["dependencies"]
    work = Path(tempfile.mkdtemp(prefix="TilekinCustom-"))
    print("Testing", version, "in", work, flush=True)
    (work / "AllowTilekinQA").touch()
    for name in ["Assets", "ProjectSettings", "Packages"]:
        (work / name).mkdir()
    (work / "Packages/manifest.json").write_text(json.dumps({"dependencies": deps}))
    (work / "ProjectSettings/ProjectVersion.txt").write_text("m_EditorVersion: " + version + "\n")
    for step, args in [
        ("import", ["-importPackage", str(folder / ("Tilekin-" + stem + ".unitypackage"))]),
        ("verify", ["-executeMethod", "Tilekin.Editor.InstallationCheck.Run"])
    ]:
        log = work / (step + ".log")
        subprocess.run([str(editor), "-batchmode", "-quit", "-projectPath", str(work), "-logFile", str(log)] + args,
                       check=True, timeout=600)
        if re.search(r"error CS\d+|Exception:|GUI Error:|Assertion failed|FAILED ",log.read_text(errors="replace")):
            raise RuntimeError("Check " + str(log))
        print(version, "passed", step, flush=True)

if __name__ == "__main__":
    for editor in sys.argv[1:]:
        test(editor)
