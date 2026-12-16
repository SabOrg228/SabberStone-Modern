"""Build the two Windows release assets from prepared card data."""

import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

import bundle

HERE = bundle.HERE
DESKTOP = HERE / "desktop"
OUT = DESKTOP / "target" / "assets"
BACKEND = DESKTOP / "backend"


def run(*args, cwd=bundle.ROOT):
    subprocess.run(args, cwd=cwd, check=True)


def build(tag):
    if not re.fullmatch(r"v(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*))?", tag):
        raise SystemExit("Expected vMAJOR.MINOR or vMAJOR.MINOR.PATCH")
    version = tag[1:] + (".0" if tag.count(".") == 1 else "")
    os.environ.update(CARGO_BUILD_JOBS="2", DOTNET_PROCESSOR_COUNT="2")
    OUT.mkdir(parents=True, exist_ok=True)
    console = OUT / f"SabberStone-Modern-{tag}-win-x64.exe"
    setup = OUT / f"SabberStone-Lab-{tag}-win-x64-setup.exe"
    with tempfile.TemporaryDirectory() as tmp:
        work = Path(tmp)
        app = work / "lab"
        publish = [
            "dotnet", "publish", "core-extensions/SabberStoneCoreConsole",
            "-c", "Release", "-r", "win-x64", "--self-contained", "true",
            "-m:1", "-p:DebugType=None", f"-p:Version={version}",
        ]
        run(*publish, "-p:PublishSingleFile=true", "-p:IncludeNativeLibrariesForSelfExtract=true",
            "-o", work / "cli")
        shutil.copyfile(work / "cli/SabberStoneCoreConsole.exe", console)
        run(*publish, "-o", app / "engine")
        run(sys.executable, HERE / "bundle.py", app, HERE / "codec")
        # Only the desktop bundle has a native title bar.
        index = app / "index.html"
        html = index.read_text(encoding="utf-8")
        index.write_text(html.replace('<html lang="en">', '<html lang="en" class="desktop">', 1),
                         encoding="utf-8")
        run(sys.executable, "-m", "unittest", "discover", "-s", HERE, cwd=app)
        data = []
        for name in ("engine", "build.json", "support.json", "benchmark.json",
                     "tournament.example.json", "index.html", "app.js", "style.css"):
            data.extend(["--add-data", f"{app / name}:{name if name == 'engine' else '.'}"])
        run(sys.executable, "-m", "PyInstaller", "--noconfirm", "--onedir",
            "--name", "backend", "--distpath", DESKTOP, "--hidden-import", "lab",
            *data, app / "lab.py", cwd=work)
        (BACKEND / "backend.exe").replace(BACKEND / "LabServer.exe")
        for name in ("LICENSE", "THIRD_PARTY_SOURCE.md"):
            shutil.copyfile(app / name, BACKEND / name)
        shutil.copyfile(bundle.ROOT / "NOTICE.md", BACKEND / "NOTICE.md")
        run(sys.executable, HERE / "smoke_windows.py", console, BACKEND / "LabServer.exe",
            cwd=work)
        config = work / "version.json"
        config.write_text(json.dumps({"version": version}))
        run("npx.cmd", "--yes", "@tauri-apps/cli@2.13.1", "build", "--config", config,
            "--", "--locked", cwd=DESKTOP)
        installer = DESKTOP / "target/release/bundle/nsis" / f"SabberStone Lab_{version}_x64-setup.exe"
        shutil.copyfile(installer, setup)
    with (OUT / "SHA256SUMS.txt").open("w", encoding="ascii", newline="\n") as sums:
        for path in (console, setup):
            with path.open("rb") as stream:
                sums.write(f"{hashlib.file_digest(stream, 'sha256').hexdigest()}  {path.name}\n")


if __name__ == "__main__":
    build(sys.argv[1])
