"""Local SabberStone Lab. One console process at a time."""

import argparse
import csv
import json
import os
import secrets
import shutil
import signal
import subprocess
import sys
import tempfile
import threading
import time
import webbrowser
from collections import Counter
from datetime import datetime
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

import benchmark
import tournament
from review import engine_command, review
from codec.lab_build import publish
from codec.lab_dataset import POLICIES, encode, inspect_batch, lines, read, require, sha, verify

HOME = Path(__file__).resolve().parent
ENGINE = HOME / "engine"
LIBRARY = Path.home() / "SabberStone Lab" / "decks.json"
SUPPORT = HOME / "support.json"
LIMITS = (
    "MaxTurns",
    "MaxActions",
    "MaxSeconds",
    "SearchWidth",
    "SearchDepth",
    "SearchNodes",
)
SPLITS = ("train", "validation", "test", "transfer")


def load_decks():
    return read(LIBRARY) if LIBRARY.exists() else {}


def save_decks(data):
    require(all(isinstance(v, str) for v in data.values()), "Invalid deck library.")
    LIBRARY.parent.mkdir(exist_ok=True)
    with tempfile.NamedTemporaryFile(
        dir=LIBRARY.parent, delete=False, mode="w", encoding="utf-8"
    ) as temp:
        temp.write(encode(data))
    Path(temp.name).replace(LIBRARY)


def configuration(form):
    c = form["config"]
    require(
        type(c["Swap"]) is bool and type(c["Games"]) is int and 1 <= c["Games"] <= 1000,
        "Games must be 1–1000.",
    )
    require(
        all(type(c[k]) is int and 0 < c[k] < 2**31 for k in LIMITS),
        "Use positive integer limits.",
    )
    for key in "AB":
        side = c[key]
        require(
            isinstance(side["Code"], str) and side["Code"].strip(), f"Enter deck {key}."
        )
        require(side["Policy"] in POLICIES, "Unknown policy.")
    for obj in (c, c["A"], c["B"]):
        require(
            type(obj["Seed"]) is int
            and 0
            <= obj["Seed"]
            <= 2**31 - 1 - (c["Games"] - 1) // (2 if c["Swap"] else 1),
            "Seed out of range.",
        )
    require(form["mode"] in ("stats", "dataset"), "Unknown mode.")
    return c


def jobs(form):
    c = configuration(form)
    paired = form["mode"] == "dataset"
    if paired:
        require(
            c["Swap"] and c["Games"] % 2 == 0, "Datasets require complete mirror pairs."
        )
        sides = form["sides"]
        require(sides in ("AB", "A", "B"), "Select a side.")
        require(type(form["excludeRandom"]) is bool, "Invalid Random filter.")
        selected = [
            k for k in sides if not form["excludeRandom"] or c[k]["Policy"] != "random"
        ]
        require(selected, "No sides left after filtering Random.")
        counts = form["split"]
        require(
            set(counts) == set(SPLITS)
            and all(type(n) is int and n >= 0 for n in counts.values())
            and sum(counts.values()) == c["Games"] // 2,
            "Assign each mirror pair to a split.",
        )
        require(
            counts["transfer"] in (0, c["Games"] // 2),
            "Use separate decks for transfer.",
        )
    else:
        selected, counts = [], {"stats": c["Games"]}
    offset = 0
    for split in (*SPLITS, "stats"):
        remaining = counts.get(split, 0) * (2 if paired else 1)
        while remaining:
            size = min(remaining, 4)
            cfg = dict(c, Games=size, Seed=c["Seed"] + offset)
            for k in "AB":
                cfg[k] = dict(c[k], Seed=c[k]["Seed"] + offset)
            yield dict(config=cfg, split=split, sides=selected)
            offset += size // 2 if c["Swap"] else size
            remaining -= size


def provenance():
    info = read(HOME / "build.json")
    for path, digest in info["files"].items():
        if path.endswith(".dll"):
            require(sha(ENGINE / Path(path).name) == digest, "Changed engine: " + path)
    require(sha(SUPPORT) == info["registry"], "Changed support registry.")
    return info


class Stopped(Exception):
    pass


class Session:
    def __init__(self):
        self.lock = threading.Lock()
        self.stop = threading.Event()
        self.state = {"phase": "Idle", "busy": False}
        self.thread = None
        self.folder = None

    def start(self, action, form):
        with self.lock:
            require(not self.state["busy"], "A task is already running.")
            if action == "benchmark":
                split = form["split"]
                form = benchmark.profile(split)
                action = "tournament"
            else:
                split = None
            if action == "tournament":
                games = tournament.schedule(form)
            else:
                configuration(form)
            self.stop.clear()
            self.folder = None
            self.state = dict(
                busy=True,
                phase="Checking",
                done=0,
            )
            if action == "tournament":
                self.state.update(tournament=form, total=len(games), split=split)
            else:
                games = None
                self.state.update(form=form, total=form["config"]["Games"])
            self.thread = threading.Thread(target=self.run, args=(action, form, games))
            self.thread.start()

    def console(self, work, cfg, check=False, samples=False, allow_match_error=False):
        config = work / "config.json"
        config.write_text(encode(cfg), encoding="utf-8")
        cmd = [
            *engine_command(),
            "--lab",
            config,
            "--registry",
            SUPPORT,
        ]
        if check:
            cmd.append("--check")
        if samples:
            cmd.append("--samples")
        flags = (
            subprocess.BELOW_NORMAL_PRIORITY_CLASS | subprocess.CREATE_NO_WINDOW
            if os.name == "nt"
            else 0
        )
        raw = work / "raw"
        with raw.open("wb") as out, (work / "err").open("wb") as err:
            if self.stop.is_set():
                raise Stopped
            with subprocess.Popen(
                cmd, cwd=ENGINE, stdout=out, stderr=err, creationflags=flags
            ) as proc:
                while proc.poll() is None:
                    if self.stop.wait(0.05):
                        proc.kill()
                        proc.wait()
                        raise Stopped
        if proc.returncode not in (0, 3):
            if allow_match_error and proc.returncode == 2 and raw.stat().st_size:
                record = json.loads(raw.read_text(encoding="utf-8-sig"))
                if record["Match"]["Status"] == "error":
                    return raw, 2
            msg = (work / "err").read_text(encoding="utf-8", errors="replace").strip()
            if not msg:
                for record in lines(raw):
                    msg = record["Match"]["Error"] or msg
            raise ValueError(msg or f"Console exited with code {proc.returncode}.")
        return raw, proc.returncode

    def run(self, action, form, games=None):
        try:
            info = provenance()
            if action == "tournament":
                self.state.update(phase="Playing")
                split = self.state.get("split")
                report = (
                    benchmark.run(self, split, form, games, info)
                    if split
                    else tournament.play(self, form, games, info)
                )
                self.state.update(phase="Complete", report=report)
                return
            with tempfile.TemporaryDirectory() as tmp:
                raw, _ = self.console(Path(tmp), form["config"], check=True)
                result = json.loads(raw.read_text(encoding="utf-8-sig"))
                require(result["Match"]["Status"] == "checked", "Deck check failed.")
                self.state.update(check=result)
            if action == "check":
                self.state.update(phase="Checked")
            else:
                plan = dict(info, jobs=list(jobs(form)))
                self.series(form, plan, action == "resume")
                self.state.update(phase="Complete")
        except Stopped:
            self.state.update(phase="Stopped")
        except Exception as exc:
            self.state.update(phase="Failed", error=str(exc))
        finally:
            self.state.update(busy=False)

    def series(self, form, plan, resume):
        dataset = form["mode"] == "dataset"
        parent = Path(form["output"]).expanduser()
        require(
            parent.is_absolute() and not str(parent).lower().startswith(("g:", "\\\\")),
            "Choose a local absolute output directory.",
        )
        require(parent.resolve().drive.lower() != "g:", "Choose a local directory.")
        if resume:
            require(Path(form["run"]).name == form["run"], "Invalid run name.")
            folder = parent / form["run"]
            require(
                folder.parent == parent
                and folder.name.startswith("lab-")
                and folder.is_dir(),
                "Invalid run.",
            )
            require(folder.resolve().parent == parent.resolve(), "Unexpected run path.")
            require(
                read(folder / "plan.json") == plan,
                "Settings or build changed. Load the original experiment.",
            )
        else:
            folder = parent / (
                datetime.now().strftime("lab-%Y%m%d-%H%M%S-") + secrets.token_hex(3)
            )
            folder.mkdir(parents=True)
            form = dict(form, run=folder.name)
            (folder / "experiment.json").write_text(encode(form), encoding="utf-8")
            (folder / "plan.json").write_text(encode(plan), encoding="utf-8")
        self.folder = folder
        self.state.update(
            form=form,
            folder=str(folder),
            run=folder.name,
            phase="Verifying",
            dataset=dataset,
        )
        path = folder / "plan.json"
        root = folder / ("jsonl" if dataset else "matches")
        if not root.exists():
            root.mkdir()
            shutil.copyfile(path, root / "plan.json")
        fingerprint = sha(path)
        require(sha(root / "plan.json") == fingerprint, "Plan mismatch.")
        groups, decks = {}, {}
        if dataset:
            _, start = verify(root, path, partial=True)
        else:
            start = len(list(root.glob("*.jsonl")))
            require(start <= len(plan["jobs"]), "Extra statistics files.")
        rows, totals = [], Counter()
        for i, job in enumerate(plan["jobs"]):
            if i == start:
                self.state.update(phase="Running")
                began = time.monotonic()
                previous = len(rows)
            if self.stop.is_set() and i >= start:
                raise Stopped
            batch = root / f"{i:05}"
            games = batch / "games.jsonl" if dataset else batch.with_suffix(".jsonl")
            if i >= start:
                with tempfile.TemporaryDirectory(dir=folder) as tmp:
                    work = Path(tmp)
                    raw, code = self.console(work, job["config"], samples=dataset)
                    if dataset:
                        packet = work / "batch"
                        packet.mkdir()
                        # Check cross-packet duplicates before exposing the new directory.
                        staging = work / "checked"
                        staging.mkdir()
                        publish(raw, packet, staging, i, job, fingerprint, code)
                        candidate = staging / batch.name
                        inspect_batch(candidate, job, groups, decks)
                        candidate.rename(batch)
                    else:
                        raw.rename(games)
            elif dataset:
                inspect_batch(batch, job, groups, decks)
            if dataset:
                metrics = read(batch / "metrics.json")
                totals["selected"] += metrics.get("selected", 0)
                totals["filtered"] += metrics.get("decisions", 0) - metrics.get(
                    "selected", 0
                )
            records = list(lines(games))
            require(len(records) == job["config"]["Games"], "Incomplete statistics.")
            for record in records:
                m = record["Match"]
                winner = (m["Outcome"] or {}).get("WinnerPlayerId")
                outcome = (
                    (m[f"Player{winner - 1}"]["Side"] if winner else "draw")
                    if m["Status"] == "completed"
                    else m["Status"]
                )
                totals[outcome] += 1
                if m["Status"] != "completed" and dataset:
                    totals["unfinished"] += len(m["Actions"])
                rows.append(
                    [
                        len(rows) + 1,
                        job["split"],
                        m["Seed"],
                        m["Player1"]["Side"],
                        m["FirstSide"],
                        m["Turns"],
                        len(m["Actions"]),
                        m["Status"],
                        outcome,
                    ]
                )
            if i >= start or i == start - 1:
                temp = folder / "statistics.tmp"
                with temp.open("w", newline="", encoding="utf-8") as f:
                    writer = csv.writer(f)
                    writer.writerow(
                        [
                            "game",
                            "split",
                            "seed",
                            "seat1",
                            "first",
                            "turns",
                            "actions",
                            "status",
                            "result",
                        ]
                    )
                    writer.writerows(rows)
                temp.replace(folder / "statistics.csv")
                speed = (
                    (len(rows) - previous) / (time.monotonic() - began)
                    if i >= start
                    else 0
                )
                self.state.update(
                    done=len(rows), speed=round(speed, 2), totals=dict(totals)
                )
        if dataset:
            self.state.update(phase="Verifying")
            verify(root, path)


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def send(self, body, mime="application/json", status=200):
        if isinstance(body, dict):
            body = encode(body).encode()
        self.send_response(status)
        self.send_header("Content-Type", mime + "; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("Referrer-Policy", "no-referrer")
        self.send_header(
            "Content-Security-Policy",
            "default-src 'self'; frame-ancestors 'none'; base-uri 'none'",
        )
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        if self.headers.get("Host") != host:
            return self.send_error(403)
        assets = {
            "/": ("index.html", "text/html"),
            "/tournament.example.json": ("tournament.example.json", "application/json"),
            "/style.css": ("style.css", "text/css"),
            "/app.js": ("app.js", "text/javascript"),
        }
        if self.path not in assets:
            return self.send_error(404)
        name, mime = assets[self.path]
        self.send((HOME / name).read_bytes(), mime)

    def do_POST(self):
        if (
            self.headers.get("Host") != host
            or self.headers.get("Origin") != "http://" + host
            or self.headers.get("X-Lab") != token
        ):
            return self.send_error(403)
        try:
            n = int(self.headers["Content-Length"])
            require(0 < n <= 131072, "Invalid request size.")
            data = json.loads(self.rfile.read(n))
            action = self.path[1:]
            if action in ("check", "start", "resume", "tournament", "benchmark"):
                session.start(action, data)
            elif action == "tournament-csv":
                rows = session.state["report"]["games"]
                return self.send(
                    tournament.export(rows, data.get("pair")).encode(), "text/csv"
                )
            elif action == "review":
                with session.lock:
                    require(not session.state["busy"], "A task is already running.")
                    result = review(
                        Path(data["folder"]),
                        data["game"],
                        data.get("fork"),
                        data.get("bot"),
                        data.get("view", False),
                    )
                return self.send(result)
            elif action == "stop":
                session.stop.set()
            elif action == "csv":
                return self.send(
                    (session.folder / "statistics.csv").read_bytes(), "text/csv"
                )
            elif action == "open":
                target = session.folder
                if session.state.get("dataset"):
                    target = target / "jsonl"
                require(target.is_dir(), "Output unavailable.")
                if os.name == "nt":
                    os.startfile(target)
                else:
                    webbrowser.open(target.as_uri())
            elif action == "decks":
                with session.lock:
                    save_decks(data)
            elif action == "init":
                return self.send(
                    dict(
                        output=str(LIBRARY.parent),
                        decks=load_decks(),
                        **session.state,
                    )
                )
            elif action != "state":
                return self.send_error(404)
            self.send(session.state.copy())
        except Exception as exc:
            self.send({"error": str(exc)}, status=400)


def lower_priority():
    if os.name != "nt":
        os.nice(5)
    else:
        import ctypes

        ctypes.windll.kernel32.SetPriorityClass(
            ctypes.windll.kernel32.GetCurrentProcess(),
            subprocess.BELOW_NORMAL_PRIORITY_CLASS,
        )


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--no-browser", action="store_true")
    cli.add_argument("--desktop", action="store_true", help=argparse.SUPPRESS)
    args = cli.parse_args()
    lower_priority()
    session = Session()
    token = secrets.token_urlsafe(32)
    with ThreadingHTTPServer(("127.0.0.1", 0), Handler) as server:
        host = "127.0.0.1:" + str(server.server_port)
        url = f"http://{host}/#{token}"
        if args.desktop:
            def watch_parent():
                sys.stdin.buffer.read(1)
                session.stop.set()
                server.shutdown()

            threading.Thread(target=watch_parent, daemon=True).start()
        print("Open", url, "\nPress Ctrl+C here to quit.", flush=True)
        if not args.no_browser:
            webbrowser.open(url)
        signal.signal(signal.SIGTERM, signal.default_int_handler)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            session.stop.set()
            if session.thread:
                session.thread.join()
