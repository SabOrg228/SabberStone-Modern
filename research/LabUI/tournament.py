"""Plan or play a Wild tournament. Results are relative to the row entrant."""

import argparse
import csv
import io
import json
import math
import signal
import sys
import tempfile
from itertools import combinations
from pathlib import Path

from codec.lab_dataset import require

LIMIT_STATUSES = {"action_limit", "turn_limit", "game_time_limit"}


def schedule(spec):
    from lab import LIMITS, POLICIES, configuration

    mode, decks, bots = spec["mode"], spec["decks"], spec["bots"]
    require(mode in ("decks", "bots"), "Choose decks or bots.")
    require(
        isinstance(decks, dict) and len(decks) >= (2 if mode == "decks" else 1),
        "Too few decks.",
    )
    require(
        isinstance(bots, list)
        and all(b in POLICIES for b in bots)
        and len(set(bots)) == len(bots)
        and (len(bots) == 1 if mode == "decks" else len(bots) >= 2),
        "Use one fixed bot for decks or distinct bots for bot comparison.",
    )
    for name, code in decks.items():
        require(
            name.strip() == name
            and name
            and name[0] not in "=+-@"
            and name.isprintable()
            and isinstance(code, str)
            and code.strip(),
            "Invalid deck name or code.",
        )
    require(
        len({code.strip() for code in decks.values()}) == len(decks),
        "Duplicate deck code.",
    )
    require(set(spec["limits"]) == set(LIMITS), "Expected all six Lab limits.")
    rounds = spec["rounds"]
    entrants = sorted(decks) if mode == "decks" else bots
    count = len(entrants) * (len(entrants) - 1) * (1 if mode == "decks" else len(decks))
    require(
        type(rounds) is int and rounds > 0 and rounds * count <= 1000,
        "Use positive rounds and at most 1000 games.",
    )
    seed = spec["seed"]
    require(type(seed) is int and 0 <= seed <= 2**31 - rounds, "Invalid seed range.")
    games = []
    for a, b in combinations(entrants, 2):
        for shared in [None] if mode == "decks" else sorted(decks):
            for i in range(rounds):
                for left, right in ((a, b), (b, a)):
                    games.append(
                        dict(
                            game=len(games) + 1,
                            seed=seed + i,
                            seat1=left,
                            seat2=right,
                            deck1=shared or left,
                            deck2=shared or right,
                            bot1=left if shared else bots[0],
                            bot2=right if shared else bots[0],
                        )
                    )
    configuration(dict(mode="stats", config=config(spec, games[0])))
    return games


def config(spec, g):
    def side(n):
        return dict(
            Code=spec["decks"][g["deck" + n]], Policy=g["bot" + n], Seed=g["seed"]
        )

    return dict(
        spec["limits"], Games=1, Swap=False, Seed=g["seed"], A=side("1"), B=side("2")
    )


def wilson(wins, n):
    if not n:
        return None
    z = 1.959963984540054
    p = wins / n
    center = p + z * z / (2 * n)
    radius = z * math.sqrt((p * (1 - p) + z * z / (4 * n)) / n)
    return [
        0 if wins == 0 else (center - radius) / (1 + z * z / n),
        1 if wins == n else (center + radius) / (1 + z * z / n),
    ]


def matrix(rows):
    cells = {}
    for g in rows:
        for x, y in ((g["seat1"], g["seat2"]), (g["seat2"], g["seat1"])):
            c = cells.setdefault(x, {}).setdefault(
                y,
                dict(
                    wins=0,
                    draws=0,
                    losses=0,
                    completed=0,
                    first=0,
                    firstWins=0,
                    limits=0,
                    errors=0,
                ),
            )
            if g["status"] == "completed":
                c["completed"] += 1
                c[
                    "wins" if g["winner"] == x else "losses" if g["winner"] else "draws"
                ] += 1
                if g["first"] == x:
                    c["first"] += 1
                    c["firstWins"] += int(g["winner"] == x)
            else:
                c["limits" if g["status"] in LIMIT_STATUSES else "errors"] += 1
    for opponents in cells.values():
        for c in opponents.values():
            c["win95"] = wilson(c["wins"], c["completed"])
    return cells


def result(g, m):
    seats = {"A": g["seat1"], "B": g["seat2"]}
    first = seats.get(m["FirstSide"])
    status = m["Status"]
    winner = None
    if status == "completed":
        outcome = m["Outcome"]
        require(first and outcome["Completed"], "Invalid completed game.")
        player = outcome["WinnerPlayerId"]
        require(player in (None, 2, 3), "Unknown winner.")
        if player:
            winner = seats[m[f"Player{player - 1}"]["Side"]]
    return dict(
        g,
        first=first,
        status=status,
        winner=winner,
        turns=m["Turns"],
        actions=len(m["Actions"]),
        error=m["Error"],
    )


def play(session, spec, games, info, measure=False):
    rows = []
    with tempfile.TemporaryDirectory() as tmp:
        for g in games:
            try:
                cfg = config(spec, g)
                if measure:
                    cfg["MeasureDecisions"] = True
                raw, _ = session.console(Path(tmp), cfg, allow_match_error=True)
                m = json.loads(raw.read_text(encoding="utf-8-sig"))["Match"]
                row = result(g, m)
                if measure:
                    timings = m["Timings"]
                    require(
                        all(t["Side"] in ("A", "B") for t in timings),
                        "Invalid timing side.",
                    )
                    if row["status"] == "completed":
                        require(
                            len(timings) == row["actions"], "Missing decision times."
                        )
                    for side, key in (("A", "ms1"), ("B", "ms2")):
                        row[key] = [
                            t["Milliseconds"] for t in timings if t["Side"] == side
                        ]
            except ValueError as exc:
                row = dict(
                    g,
                    first=None,
                    status="error",
                    winner=None,
                    turns=None,
                    actions=None,
                    error=str(exc),
                )
                if measure:
                    row.update(ms1=[], ms2=[])
            rows.append(row)
            session.state.update(done=len(rows))
    return dict(spec=spec, build=info, games=rows, matrix=matrix(rows))


def export(rows, pair=None):
    buf = io.StringIO()
    # The HTTP JSON encoder sorts object keys. Keep the same columns after a round trip.
    columns = "game seed seat1 seat2 deck1 deck2 bot1 bot2 first status winner turns actions error".split()
    if "ms1" in rows[0]:
        columns.extend(("ms1", "ms2"))
    writer = csv.DictWriter(buf, fieldnames=columns)
    writer.writeheader()
    count = 0
    for g in rows:
        if pair is None or sorted(pair) == sorted((g["seat1"], g["seat2"])):
            row = g.copy()
            if row["error"]:
                row["error"] = "Error: " + row["error"]
            writer.writerow(row)
            count += 1
    require(count, "Unknown pair.")
    return buf.getvalue()


def main():
    from lab import Session, Stopped, lower_priority, provenance

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=["plan", "run", "csv"])
    parser.add_argument("file", type=Path)
    parser.add_argument("--pair", nargs=2)
    args = parser.parse_args()
    lower_priority()
    try:
        data = json.loads(args.file.read_bytes())
        if args.action == "csv":
            sys.stdout.buffer.write(export(data["games"], args.pair).encode())
            return 0
        require(not args.pair, "--pair is for csv only.")
        games = schedule(data)
        if args.action == "plan":
            print(json.dumps(dict(spec=data, games=games)))
            return 0
        session = Session()
        signal.signal(signal.SIGINT, lambda *_: session.stop.set())
        report = play(session, data, games, provenance())
        print(json.dumps(report))
        return 3 if any(g["status"] != "completed" for g in report["games"]) else 0
    except (
        ValueError,
        KeyError,
        IndexError,
        TypeError,
        OSError,
        AttributeError,
    ) as exc:
        print(json.dumps(dict(error=str(exc))), file=sys.stderr)
        return 2
    except (KeyboardInterrupt, Stopped):
        return 130


if __name__ == "__main__":
    sys.exit(main())
