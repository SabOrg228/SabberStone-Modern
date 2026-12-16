"""Finish a local Lab installation after dotnet publish."""

import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BIN = "core-extensions/SabberStoneCoreConsole/bin/Release/net8.0/"
MODULES = {
    "lab_build.py": "467ec9e569eb8d2a6ccbf18405cb08ed80fd8324023665644dd2b540886441ac",
    "lab_dataset.py": "1a4c60d83b6016e969f17f706851beb9e665985c07b4352dd9bd9e1a32e84677",
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def bundle(dest, parser, registry, base):
    engine = dest / "engine"
    files = {BIN + p.name: digest(p) for p in engine.glob("SabberStone*.dll")}
    if len(files) != 4:
        raise ValueError("Publish the console to the engine directory first.")
    for name in (
        "CardDefs.xml",
        "CardText.xml",
        "PlayErrors.xml",
        "AssembleTemplates.tsv",
    ):
        key = ".hearthstone-data/" + name
        files[key] = digest(ROOT / key)
    vendor = dest / "codec"
    vendor.mkdir(exist_ok=True)
    (vendor / "__init__.py").touch()
    for name, expected in MODULES.items():
        src = parser / name
        if hashlib.sha256(src.read_bytes().replace(b"\r\n", b"\n")).hexdigest() != expected:
            raise ValueError("Unexpected HearthAI module: " + name)
        shutil.copyfile(src, vendor / name)
    for name in (
        "lab.py",
        "experiment.py",
        "benchmark.py",
        "benchmark.json",
        "tournament.py",
        "tournament.example.json",
        "experiment.example.json",
        "review.py",
        "index.html",
        "app.js",
        "style.css",
        "README.md",
        "Start.cmd",
    ):
        shutil.copyfile(HERE / name, dest / name)
    shutil.copyfile(ROOT / "LICENSE", dest / "LICENSE")
    shutil.copyfile(
        ROOT / "core-extensions/SabberStoneSilverfish/THIRD_PARTY_SOURCE.md",
        dest / "THIRD_PARTY_SOURCE.md",
    )
    if registry:
        shutil.copyfile(registry, dest / "support.json")
    else:
        (dest / "support.json").write_text(
            json.dumps(dict(Build=255130, Effects={}, Combinations={}, Pools={}))
        )
    info = dict(
        base=base,
        files=files,
        registry=digest(dest / "support.json"),
        schema="sabberstone.lab.v2",
        source="synthetic",
        rules=255130,
    )
    (dest / "build.json").write_text(json.dumps(info, indent=2), encoding="utf-8")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("destination", type=Path)
    cli.add_argument("parser", type=Path)
    cli.add_argument("--registry", type=Path)
    cli.add_argument("--base")
    args = cli.parse_args()
    bundle(
        args.destination,
        args.parser,
        args.registry,
        args.base
        or subprocess.check_output(
            ["git", "rev-parse", "HEAD"], cwd=ROOT, text=True
        ).strip(),
    )
