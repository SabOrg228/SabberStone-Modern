"""Inspect a saved Lab game, verify it or switch bots before a decision."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import uuid

from codec.lab_dataset import POLICIES, encode, lines, read, require, sha

HOME = Path(__file__).resolve().parent
ENGINE = HOME / "engine"


def engine_command():
    app = ENGINE / "SabberStoneCoreConsole.exe"
    if app.is_file():
        return [app]
    return ["dotnet", ENGINE / "SabberStoneCoreConsole.dll"]


def load_game(folder, game):
    require(type(game) is int and game > 0, "Game numbers start at 1.")
    root = folder / "jsonl"
    dataset = root.is_dir()
    if not dataset:
        root = folder / "matches"
    packets = sorted(root.glob("*/games.jsonl" if dataset else "*.jsonl"))
    for path in packets:
        records = list(lines(path))
        if game > len(records):
            game -= len(records)
            continue
        record = records[game - 1]
        match = record["Match"]
        batch = path.parent.name if dataset else path.stem
        rows = path.with_name("trajectories.jsonl")
        if dataset and rows.exists() and match["Status"] == "completed":
            match["Decisions"] = [r for r in lines(rows) if r.pop("Game") == game - 1]
        return record, root, int(batch), game - 1, path
    raise ValueError("Game unavailable. Select a saved Lab run folder.")


def check_inputs(record, root, packet, index):
    plan = read(root / "plan.json")
    build = read(HOME / "build.json")
    require(
        plan["rules"] == build["rules"] == 255130 and plan["schema"] == build["schema"],
        "Rules or schema mismatch.",
    )
    require(plan["files"].keys() == build["files"].keys(), "Different build inputs.")
    for name, digest in build["files"].items():
        if name.endswith(".dll"):
            require(sha(ENGINE / Path(name).name) == digest, "Changed binary: " + name)
        # The console is the reader. Pin game rules, policies and card data.
        if not name.endswith("/SabberStoneCoreConsole.dll"):
            require(plan["files"][name] == digest, "Rule or policy mismatch: " + name)
    cfg = plan["jobs"][packet]["config"]
    opts = record["Options"]
    normalized = dict(opts)
    for k in ("A", "B"):
        normalized[k] = {key: v for key, v in opts[k].items() if v is not None}
    require(
        encode(cfg) == encode(normalized) and record["Match"]["Index"] == index,
        "Configuration or index mismatch.",
    )
    return cfg, build


def review(folder, game=1, fork=None, bot=None, view=False):
    require(
        folder.is_absolute() and not str(folder).lower().startswith(("g:", "\\\\")),
        "Select a local absolute path.",
    )
    folder = folder.resolve()
    require(
        folder.drive.lower() != "g:" and not folder.drive.startswith("\\\\"),
        "Select a local path.",
    )
    if folder.is_file():
        require(
            view
            and fork is None
            and folder.name.startswith("branch-")
            and folder.suffix == ".json",
            "Open a branch with --view.",
        )
        result = read(folder)
        require(result.get("Parent"), "Invalid branch.")
        return dict(result, Mode="recorded")
    record, root, packet, index, path = load_game(folder, game)
    original = record["Match"]
    if view:
        require(fork is None and bot is None, "Cannot branch in recorded view.")
        return dict(Mode="recorded", Match=original)
    require((fork is None) == (bot is None), "Specify both fork and bot.")
    if fork is not None:
        require(
            type(fork) is int and 1 <= fork <= len(original["Actions"]),
            "Invalid decision.",
        )
    cfg, build = check_inputs(record, root, packet, index)
    request = dict(Match=original, Fork=None if fork is None else fork - 1, Policy=bot)
    with tempfile.TemporaryDirectory() as tmp:
        config = Path(tmp) / "config.json"
        source = Path(tmp) / "source.json"
        config.write_text(encode(cfg), encoding="utf-8")
        source.write_text(encode(request), encoding="utf-8")
        cmd = [
            *engine_command(),
            "--lab",
            config,
            "--replay",
            source,
        ]
        flags = (
            subprocess.BELOW_NORMAL_PRIORITY_CLASS | subprocess.CREATE_NO_WINDOW
            if os.name == "nt"
            else 0
        )
        proc = subprocess.run(
            cmd,
            cwd=ENGINE,
            capture_output=True,
            creationflags=flags,
            timeout=cfg["MaxSeconds"] + 30,
        )
        require(
            proc.returncode in (0, 3),
            proc.stderr.decode(errors="replace").strip() or "Replay failed.",
        )
        result = json.loads(proc.stdout)
    if root.name == "jsonl":
        manifest = read(path.parent / "manifest.json")
        require(
            manifest["index"] == packet and manifest["plan"] == sha(root / "plan.json"),
            "Packet plan mismatch.",
        )
        for name in ("games.jsonl", "trajectories.jsonl"):
            require(
                manifest["files"][name] == sha(path.with_name(name)),
                "Packet checksum mismatch: " + name,
            )
    if fork is None:
        return dict(result, Mode="verified")
    parent = dict(
        Run=folder.name,
        Game=game,
        Packet=packet,
        Index=index,
        SHA256=hashlib.sha256(encode(record).encode()).hexdigest(),
    )
    result.update(
        Mode="branch", Parent=parent, Decision=fork, Bot=bot, Options=cfg, Build=build
    )
    dest = folder / ("branch-" + uuid.uuid4().hex + ".json")
    with dest.open("x", encoding="utf-8") as out:
        out.write(encode(result))
    return dict(result, Saved=str(dest))


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("folder", type=Path)
    cli.add_argument("--game", type=int, default=1)
    cli.add_argument("--view", action="store_true")
    cli.add_argument("--fork", type=int)
    cli.add_argument("--bot", choices=POLICIES)
    position = cli.add_mutually_exclusive_group()
    position.add_argument("--decision", type=int)
    position.add_argument("--turn", type=int)
    args = cli.parse_args()
    try:
        require(
            args.fork is None or (args.decision is None and args.turn is None),
            "Select a position separately from branching.",
        )
        result = review(
            args.folder.absolute(), args.game, args.fork, args.bot, args.view
        )
        match = result["Match"]
        if args.decision is not None or args.turn is not None:
            rows = match.get("Decisions", [])
            i = (
                args.decision - 1
                if args.decision is not None
                else next(
                    (
                        i
                        for i, r in enumerate(rows)
                        if r["Observation"]["Turn"] == args.turn
                    ),
                    -1,
                )
            )
            require(0 <= i < len(match["Actions"]), "Position unavailable.")
            result = dict(
                Mode=result["Mode"],
                Decision=i + 1,
                Action=match["Actions"][i],
                Before=rows[i] if i < len(rows) else None,
                After=result["After"][i] if "After" in result else None,
            )
        print(encode(result))
        return 0 if args.view or match["Status"] == "completed" else 3
    except Exception as exc:
        print(encode(dict(error=str(exc))), file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
