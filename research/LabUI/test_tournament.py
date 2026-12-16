"""Run with the finished bundle on PYTHONPATH, like test_lab.py."""

import csv
import json
import unittest
from pathlib import Path

from tournament import export, matrix, result, schedule, wilson


class Tournament(unittest.TestCase):
    def setUp(self):
        self.spec = json.loads(
            Path(__file__).with_name("tournament.example.json").read_bytes()
        )

    def test_equal_budgets(self):
        games = schedule(dict(self.spec, rounds=2))
        self.assertEqual(len(games), 12)
        for i in range(0, len(games), 2):
            a, b = games[i : i + 2]
            self.assertEqual((a["seat1"], a["seat2"]), (b["seat2"], b["seat1"]))
            self.assertEqual(a["seed"], b["seed"])
            self.assertEqual(a["seed"], 42 + i // 2 % 2)
            self.assertEqual(a["bot1"], b["bot2"])
        bots = schedule(dict(self.spec, mode="bots", bots=["random", "basic-aggro"]))
        self.assertEqual(len(bots), 6)
        for g in bots:
            self.assertEqual(g["deck1"], g["deck2"])
            self.assertNotEqual(g["bot1"], g["bot2"])

    def test_silverfish_pairings(self):
        fixed = schedule(dict(self.spec, bots=["silverfish"]))
        self.assertEqual([(g["bot1"], g["bot2"]) for g in fixed], [("silverfish", "silverfish")] * 6)
        bots = ["silverfish", "random", "basic-aggro"]
        games = schedule(dict(self.spec, mode="bots", bots=bots))
        self.assertEqual(len(games), 18)
        for deck in self.spec["decks"]:
            self.assertCountEqual(
                [(g["bot1"], g["bot2"]) for g in games if g["deck1"] == deck],
                [(a, b) for a in bots for b in bots if a != b],
            )

    def test_interval_endpoints(self):
        for n in range(1, 1001):
            self.assertEqual(wilson(0, n)[0], 0)
            self.assertEqual(wilson(n, n)[1], 1)

    def test_bad_settings(self):
        for changes in (
            dict(rounds=0),
            dict(rounds=167),
            dict(seed=2**31 - 1, rounds=2),
            dict(bots=["random", "random"], mode="bots"),
            dict(decks={"a": "x", "b": "x"}),
            dict(decks={"=bad": "x", "ok": "y"}),
            dict(limits=dict(self.spec["limits"], MaxActions=0)),
        ):
            with self.subTest(changes=changes), self.assertRaises(ValueError):
                schedule(dict(self.spec, **changes))

    def test_actual_starter_and_draw(self):
        g = schedule(self.spec)[0]
        a, b = g["seat1"], g["seat2"]
        m = dict(
            Status="completed",
            FirstSide="B",
            Player1=dict(Side="A"),
            Player2=dict(Side="B"),
            Turns=5,
            Actions=[],
            Error=None,
            Outcome=dict(Completed=True, WinnerPlayerId=3),
        )
        win = result(g, m)
        draw = result(g, dict(m, Outcome=dict(Completed=True, WinnerPlayerId=None)))
        rows = [
            win,
            draw,
            dict(draw, status="turn_limit"),
            dict(draw, status="error", error="bad, list"),
        ]
        for records in (rows, [dict(r, ms1=[0.1], ms2=[1]) for r in rows]):
            saved = json.loads(json.dumps(records, sort_keys=True))
            self.assertEqual(export(records), export(saved))
        cells = matrix(rows)
        self.assertEqual(
            cells[b][a],
            dict(
                completed=2,
                first=2,
                firstWins=1,
                wins=1,
                draws=1,
                losses=0,
                limits=1,
                errors=1,
                win95=wilson(1, 2),
            ),
        )
        self.assertEqual(cells[a][b]["losses"], 1)
        self.assertEqual(cells[a][b]["first"], 0)
        self.assertAlmostEqual(cells[b][a]["win95"][0], 0.09453120573423074)
        self.assertIsNone(matrix(rows[2:])[a][b]["win95"])
        self.assertEqual(
            list(csv.DictReader(export(rows, [b, a]).splitlines()))[-1]["error"],
            "Error: bad, list",
        )
        with self.assertRaises(ValueError):
            export(rows, [a, a])
