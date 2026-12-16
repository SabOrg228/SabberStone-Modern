"""Run Lab experiments without starting the browser or HTTP server."""

import argparse
import contextlib
import json
from pathlib import Path
import signal
import sys

from codec.lab_dataset import encode, require, verify
from lab import (
    SPLITS,
    Session,
    configuration,
    jobs,
    load_decks,
    lower_priority,
    provenance,
    save_decks,
)


def arguments():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="action", required=True)
    for name in ("prepare", "check", "plan", "run", "resume"):
        cmd = commands.add_parser(name)
        cmd.add_argument("experiment", type=Path)
        if name == "prepare":
            cmd.add_argument("destination", type=Path)
            cmd.add_argument("--deck-a")
            cmd.add_argument("--deck-b")
        if name in ("prepare", "run"):
            cmd.add_argument("--output", type=Path)
        if name in ("run", "resume"):
            cmd.add_argument("--stop-file", type=Path)
            cmd.add_argument("--progress", action="store_true")
    check = commands.add_parser("verify")
    check.add_argument("folder", type=Path)
    check.add_argument("--partial", action="store_true")
    check.add_argument("--plan", type=Path)
    csv = commands.add_parser("csv")
    csv.add_argument("folder", type=Path)
    csv.add_argument("destination", type=Path)
    commands.add_parser("decks")
    save = commands.add_parser("save-deck")
    save.add_argument("name")
    save.add_argument("code")
    save.add_argument("--replace", action="store_true")
    return parser.parse_args()


def export_file(destination, data):
    dest = destination.expanduser().resolve()
    require(
        dest.drive.lower() != "g:" and not str(dest).startswith("\\"),
        "Choose a local file.",
    )
    with dest.open("xb") as output:
        output.write(data)
    return dict(path=str(dest), bytes=len(data))


def settings(args):
    form = json.loads(args.experiment.read_text(encoding="utf-8-sig"))
    if args.action == "prepare":
        for key, name in (("A", args.deck_a), ("B", args.deck_b)):
            if name:
                form["config"][key]["Code"] = load_decks()[name]
        form["run"] = ""
    if getattr(args, "output", None):
        form["output"] = str(args.output.expanduser().resolve())
    config = configuration(form)
    form.setdefault("sides", "AB")
    form.setdefault("excludeRandom", False)
    counts = form.setdefault("split", {})
    for split in SPLITS[1:]:
        counts.setdefault(split, 0)
    counts.setdefault("train", config["Games"] // 2 - sum(counts.values()))
    return form


def execute(args):
    action = args.action
    if action in ("decks", "save-deck"):
        decks = load_decks()
        if action == "save-deck":
            name, code = args.name.strip(), args.code.strip()
            require(name and code, "Enter a deck name and code.")
            require(args.replace or name not in decks, "Deck exists. Use --replace.")
            decks[name] = code
            save_decks(decks)
        return dict(decks=decks), 0
    if action == "verify":
        plan, count = verify(
            args.folder / "jsonl", args.plan or args.folder / "plan.json", args.partial
        )
        return dict(verified=count, total=len(plan["jobs"])), 0
    if action == "csv":
        data = (args.folder / "statistics.csv").read_bytes()
        return export_file(args.destination, data), 0

    form = settings(args)
    if action == "prepare":
        list(jobs(form))
        require(form.get("output"), "Specify an output folder.")
        result = export_file(args.destination, encode(form).encode())
        if form["mode"] == "dataset":
            result["estimatedBytes"] = form["config"]["Games"] * 288643
        return result, 0
    if action == "plan":
        return dict(provenance(), jobs=list(jobs(form))), 0
    session = Session()
    stop = getattr(args, "stop_file", None)
    if stop:
        require(not stop.exists(), "Stop file already exists.")
    signal.signal(signal.SIGINT, lambda *_: session.stop.set())
    signal.signal(signal.SIGTERM, lambda *_: session.stop.set())
    previous = None
    # The bundled publisher prints a diagnostic for each packet.
    with contextlib.redirect_stdout(None):
        session.start("start" if action == "run" else action, form)
        while session.thread.is_alive():
            if stop and stop.exists():
                session.stop.set()
            state = session.state.copy()
            progress = {
                k: state[k] for k in ("phase", "folder", "done", "total") if k in state
            }
            if getattr(args, "progress", False) and progress != previous:
                print(encode(progress), file=sys.stderr, flush=True)
                previous = progress
            session.thread.join(0.05)
    result = session.state
    if result["phase"] == "Failed":
        return result, 2
    if result["phase"] == "Stopped":
        return result, 130
    limited = any(k.endswith("_limit") for k in result.get("totals", {}))
    return result, 3 if limited else 0


if __name__ == "__main__":
    args = arguments()
    try:
        lower_priority()
        result, status = execute(args)
    except Exception as exc:
        result, status = dict(error=str(exc)), 2
    print(encode(result), file=sys.stderr if status == 2 else sys.stdout)
    sys.exit(status)
