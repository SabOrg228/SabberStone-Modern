"""Run one frozen benchmark split or recompute its statistics from saved games."""

import argparse
import hashlib
import json
import math
import os
import platform
import random
import signal
import statistics
import sys
from pathlib import Path

import tournament
from codec.lab_dataset import require

METHOD = dict(
    version=1, initial=1500, k=32, scale=400, replicates=1000, bootstrapSeed=17
)


def profile(split):
    data = json.loads(Path(__file__).with_suffix(".json").read_bytes())
    tuning, control = data.pop("tuning"), data.pop("control")
    require(split in ("tuning", "control"), "Unknown split.")
    require(
        not set(tuning["decks"].values()).intersection(control["decks"].values())
        and tuning["seed"] + tuning["rounds"] <= control["seed"],
        "Overlapping splits.",
    )
    return dict(data, **(control if split == "control" else tuning))


def hardware():
    cpu = platform.processor()
    if sys.platform == "win32":
        import winreg

        with winreg.OpenKey(
            winreg.HKEY_LOCAL_MACHINE, r"HARDWARE\DESCRIPTION\System\CentralProcessor\0"
        ) as key:
            cpu = winreg.QueryValueEx(key, "ProcessorNameString")[0].strip()
    elif sys.platform.startswith("linux") and Path("/proc/cpuinfo").exists():
        cpu = next(
            (
                line.split(":", 1)[1].strip()
                for line in Path("/proc/cpuinfo").read_text().splitlines()
                if line.startswith("model name")
            ),
            cpu,
        )
    return dict(
        cpu=cpu,
        logicalCpus=os.cpu_count(),
        architecture=platform.machine(),
        system=platform.platform(),
        python=platform.python_version(),
    )


def elo(rows, bots):
    ratings = dict.fromkeys(bots, METHOD["initial"])
    for g in rows:
        a, b = g["bot1"], g["bot2"]
        expected = 1 / (1 + 10 ** ((ratings[b] - ratings[a]) / METHOD["scale"]))
        score = 0.5 if g["winner"] is None else float(g["winner"] == a)
        delta = METHOD["k"] * (score - expected)
        ratings[a] += delta
        ratings[b] -= delta
    return ratings


def summarize(rows, bots):
    done = [g for g in rows if g["status"] == "completed"]
    regular = elo(done, bots)
    reverse = elo(reversed(done), bots)
    seeds = sorted({g["seed"] for g in done})
    samples = {b: [] for b in bots}
    if len(seeds) >= 2 and len(done) == len(rows):
        # Reuse the same resampled rounds across all decks and both seats.
        lookup = {(g["deck1"], g["seed"], g["bot1"]): g for g in done}
        rng = random.Random(METHOD["bootstrapSeed"])
        for _ in range(METHOD["replicates"]):
            draw = dict(zip(seeds, rng.choices(seeds, k=len(seeds))))
            trial = elo(
                (lookup[g["deck1"], draw[g["seed"]], g["bot1"]] for g in done), bots
            )
            for bot in bots:
                samples[bot].append(trial[bot])
    ratings = {}
    for bot in bots:
        times = sorted(
            t
            for g in done
            for n in ("1", "2")
            if g["bot" + n] == bot
            for t in g["ms" + n]
        )
        require(all(math.isfinite(t) and t >= 0 for t in times), "Invalid duration.")
        values = sorted(samples[bot])
        ratings[bot] = dict(
            elo=regular[bot] if done else None,
            reverseElo=reverse[bot] if done else None,
            bootstrap95=[values[24], values[974]] if values else None,
            decisions=len(times),
            medianMs=statistics.median(times) if times else None,
            p95Ms=times[math.ceil(0.95 * len(times)) - 1] if times else None,
        )
    return dict(
        ratings=ratings,
        completed=len(done),
        roundsWithResults=len(seeds),
        incomplete=len(done) != len(rows),
        limitedEvidence=len(seeds) < 10
        or len(done) != len(rows)
        or len({g["winner"] for g in done}) < 2,
    )


def score(report, split, host):
    spec, rows = report["spec"], report["games"]
    require(spec == profile(split), "Unexpected benchmark profile.")
    plan = tournament.schedule(spec)
    for game, row in zip(plan, rows, strict=True):
        require(
            all(row[k] == v for k, v in game.items()), "Game order or settings changed."
        )
        require(
            row["status"] in tournament.LIMIT_STATUSES | {"completed", "error"},
            "Unknown status.",
        )
        require(
            row["winner"] is None
            or (row["status"] == "completed" and row["winner"] in spec["bots"]),
            "Invalid winner.",
        )
        if row["status"] == "completed":
            require(
                len(row["ms1"]) + len(row["ms2"]) == row["actions"], "Missing timings."
            )
    identity = dict(
        split=split,
        hardware=host,
        method=METHOD,
        build=report["build"],
        spec=spec,
        order=plan,
    )
    series = hashlib.sha256(json.dumps(identity, sort_keys=True).encode()).hexdigest()
    return dict(
        report,
        matrix=tournament.matrix(rows),
        split=split,
        hardware=host,
        method=METHOD,
        series=series,
        **summarize(rows, spec["bots"]),
    )


def run(session, split, spec, games, info):
    host = hardware()
    report = tournament.play(session, spec, games, info, measure=True)
    return score(report, split, host)


def main():
    from lab import Session, Stopped, lower_priority, provenance

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=["plan", "run", "score"])
    parser.add_argument("input", help="tuning or control, or a results JSON for score")
    args = parser.parse_args()
    lower_priority()
    try:
        if args.action == "score":
            data = json.loads(Path(args.input).read_bytes())
            report = score(data, data["split"], data["hardware"])
            require(
                report["series"] == data["series"] and data["method"] == METHOD,
                "Series mismatch.",
            )
        else:
            spec = profile(args.input)
            games = tournament.schedule(spec)
            if args.action == "plan":
                print(
                    json.dumps(
                        dict(split=args.input, spec=spec, games=games, method=METHOD)
                    )
                )
                return 0
            session = Session()
            signal.signal(signal.SIGINT, lambda *_: session.stop.set())
            report = run(session, args.input, spec, games, provenance())
        print(json.dumps(report, allow_nan=False))
        return 3 if report["incomplete"] else 0
    except (
        ValueError,
        KeyError,
        TypeError,
        OSError,
        AttributeError,
        OverflowError,
    ) as exc:
        print(json.dumps(dict(error=str(exc))), file=sys.stderr)
        return 2
    except (KeyboardInterrupt, Stopped):
        return 130


if __name__ == "__main__":
    sys.exit(main())
