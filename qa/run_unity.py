"""Test packaged builds with installed Unity editors, each in a fresh project.

Run python3 build.py first. Pass absolute editor executable paths on the command line.
Each invocation prints its disposable project directory, including preserved logs.
"""
import argparse
import json
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
CONFIG = json.loads((ROOT / "package/package.json").read_text(encoding="utf-8"))


def verify(editor):
    version = subprocess.check_output([str(editor), "-version"], text=True, timeout=45)
    match = re.search(r"6000\.[37]\.\d+[a-z]\d+", version)
    if not match:
        raise ValueError("Expected a Unity 6000.3 or 6000.7 executable")
    full = match[0]
    line = full.rsplit(".", 1)[0]
    archive = ROOT / "dist" / line / f"{CONFIG['name']}-{CONFIG['version']}-{line}.tgz"
    if not archive.is_file():
        raise FileNotFoundError(archive)
    root = Path(tempfile.mkdtemp(prefix="TilekinQA-" + line + "-"))
    print(f"Testing {archive.name} in {root}", flush=True)
    scripts = root / "Assets/Editor"
    scripts.mkdir(parents=True)
    (root / "Packages").mkdir()
    (root / "ProjectSettings").mkdir()
    (root / "ProjectSettings/ProjectVersion.txt").write_text(f"m_EditorVersion: {full}\n")
    shutil.copy2(archive, root / archive.name)
    manifest = {"dependencies": {CONFIG["name"]: "file:../" + archive.name}}
    (root / "Packages/manifest.json").write_text(json.dumps(manifest))
    (root / "AllowTilekinQA").touch()
    checks = ["LaunchCheck", "StudioPolishCheck", "TutorialCheck", "FeatureLessonCheck"]
    regression = ["CandidateCheck", "RegressionCheck", "FirstProjectCheck", "PaintPlaybackCheck", "FastPlayCheck"]
    helpers = ["StudioToolsCheck", "RuleTileCheck", "WorkshopPreviews", "ReleaseCheck", "TourCheck"]
    for name in checks + regression + helpers:
        shutil.copy2(ROOT / "qa" / (name + ".cs"), scripts)
    for name in checks + ["FeatureLessonCheck-compact"] + regression:
        method = name.split("-")[0] + ".Run"
        log = root / (name + ".log")
        args = [str(editor), "-batchmode", "-projectPath", str(root), "-logFile", str(log), "-executeMethod", method]
        if name in ("CandidateCheck", "RegressionCheck"):
            args.append("-quit")
        if name.endswith("-compact"):
            args.append("-compactLessons")
        subprocess.run(args, check=True, timeout=600)
        output = log.read_text(encoding="utf-8", errors="replace")
        if re.search(r"error CS\d+|Exception:|GUI Error:|Assertion failed|FAILED ", output):
            raise RuntimeError(f"Check {log} for editor errors")
        print(f"{full} passed {name}", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("editors", type=Path, nargs="+")
    for path in parser.parse_args().editors:
        verify(path.resolve())
