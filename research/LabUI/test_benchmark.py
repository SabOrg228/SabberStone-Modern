"""Run with the finished bundle on PYTHONPATH."""

import unittest
from unittest.mock import patch

import benchmark
import tournament


class Benchmark(unittest.TestCase):
    def setUp(self):
        self.spec = benchmark.profile("control")
        self.a, self.b = self.spec["bots"]
        self.rows = [
            dict(
                g,
                status="completed",
                first=g["seat1"],
                winner=self.a,
                actions=3,
                ms1=[0, 2],
                ms2=[4],
            )
            for g in tournament.schedule(self.spec)
        ]

    def score(self, rules=255130):
        return benchmark.score(
            dict(spec=self.spec, games=self.rows, build=dict(rules=rules)),
            "control",
            {"cpu": "test"},
        )

    def test_splits(self):
        tune = benchmark.profile("tuning")
        self.assertTrue(
            set(tune["decks"].values()).isdisjoint(self.spec["decks"].values())
        )
        self.assertEqual(len(tournament.schedule(tune)), 2)
        self.assertEqual(len(self.rows), 24)
        self.assertEqual({g["seed"] for g in self.rows}, set(range(7001, 7007)))
        with self.assertRaises(ValueError):
            benchmark.profile("test")

    def test_order_and_draw(self):
        bots = self.spec["bots"]
        self.assertEqual(
            benchmark.elo(self.rows[:1], bots), {self.a: 1516, self.b: 1484}
        )
        self.assertEqual(
            benchmark.elo([dict(self.rows[0], winner=None)], bots),
            dict.fromkeys(bots, 1500),
        )
        self.rows[1]["winner"] = self.b
        result = self.score()
        r = result["ratings"][self.a]
        self.assertNotEqual(r["elo"], r["reverseElo"])
        self.assertEqual(r["decisions"], 36)
        self.assertEqual((r["medianMs"], r["p95Ms"]), (2, 4))
        self.assertLess(*r["bootstrap95"])
        self.assertTrue(result["limitedEvidence"])
        self.assertEqual(result, self.score())

    def test_empty_and_partial(self):
        for row in self.rows:
            row.update(status="action_limit", winner=None)
        self.rows[0]["status"] = "error"
        report = self.score()
        self.assertEqual(report["completed"], 0)
        self.assertTrue(report["incomplete"])
        self.assertIsNone(report["ratings"][self.a]["elo"])
        self.assertIsNone(report["ratings"][self.a]["medianMs"])
        self.assertEqual(report["matrix"][self.a][self.b]["limits"], 23)
        self.rows[1].update(status="completed", winner=self.a)
        r = self.score()["ratings"][self.a]
        self.assertEqual(r["elo"], 1516)
        self.assertIsNone(r["bootstrap95"])

    def test_series(self):
        original = self.score()["series"]
        self.assertNotEqual(original, self.score(255131)["series"])
        self.spec["limits"]["SearchNodes"] += 1
        with patch.object(benchmark, "profile", return_value=self.spec):
            self.assertNotEqual(original, self.score()["series"])

    def test_corrupt_rows(self):
        for update in (
            dict(game=3),
            dict(seed=42),
            dict(winner="unknown"),
            dict(ms1=[]),
            dict(ms1=[-1, 0]),
        ):
            old = self.rows[0]
            self.rows[0] = dict(old, **update)
            with self.subTest(update=update), self.assertRaises(ValueError):
                self.score()
            self.rows[0] = old
        self.rows.pop()
        with self.assertRaises(ValueError):
            self.score()
