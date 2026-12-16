"""Run with the finished bundle on PYTHONPATH. No matches are started."""

import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import experiment
from codec import lab_dataset

from lab import jobs, LIMITS


class Scheduling(unittest.TestCase):
    def setUp(self):
        self.cfg = dict.fromkeys(LIMITS, 10)
        self.cfg.update(
            Games=10,
            Seed=42,
            Swap=True,
            A=dict(Code="a", Seed=17, Policy="basic-aggro"),
            B=dict(Code="b", Seed=29, Policy="random"),
        )
        self.form = dict(
            config=self.cfg,
            mode="dataset",
            sides="AB",
            excludeRandom=True,
            split=dict(train=3, validation=1, test=1, transfer=0),
        )

    def test_seed_groups_and_filters(self):
        planned = list(jobs(self.form))
        self.assertEqual(
            [j["split"] for j in planned], ["train", "train", "validation", "test"]
        )
        self.assertEqual([j["config"]["Games"] for j in planned], [4, 2, 2, 2])
        self.assertEqual([j["config"]["Seed"] for j in planned], [42, 44, 45, 46])
        self.assertEqual([j["config"]["B"]["Seed"] for j in planned], [29, 31, 32, 33])
        self.assertTrue(all(j["sides"] == ["A"] for j in planned))

    def test_silverfish_selection(self):
        self.cfg["A"]["Policy"] = "silverfish"
        planned = list(jobs(self.form))
        self.assertEqual([j["sides"] for j in planned], [["A"]] * 4)
        self.assertEqual([j["config"]["A"]["Policy"] for j in planned], ["silverfish"] * 4)
        self.cfg["A"]["Policy"] = "invalid"
        with self.assertRaisesRegex(ValueError, "Unknown policy"):
            list(jobs(self.form))

    def test_silverfish_batches_keep_policies_separate(self):
        examples = [
            dict(split="train", policy="silverfish"),
            dict(split="train", policy="random"),
            dict(split="test", policy="silverfish"),
        ]
        with patch.object(lab_dataset, "examples", return_value=examples), patch.object(
            lab_dataset, "collate", side_effect=list
        ):
            self.assertEqual(
                list(lab_dataset.batches(None, None, "train", "silverfish")),
                [[examples[0]]],
            )

    def test_no_selected_examples(self):
        self.form["sides"] = "B"
        with self.assertRaisesRegex(ValueError, "No sides"):
            list(jobs(self.form))

    def test_transfer_separate(self):
        self.form["split"].update(train=2, transfer=1)
        with self.assertRaisesRegex(ValueError, "separate decks"):
            list(jobs(self.form))

    def test_odd_statistics(self):
        self.cfg.update(Games=9, Swap=False)
        with self.assertRaisesRegex(ValueError, "mirror"):
            list(jobs(self.form))
        self.form["mode"] = "stats"
        planned = list(jobs(self.form))
        self.assertEqual([j["config"]["Seed"] for j in planned], [42, 46, 50])
        self.assertEqual([j["config"]["Games"] for j in planned], [4, 4, 1])

    def test_filter_must_be_boolean(self):
        self.form["excludeRandom"] = "false"
        with self.assertRaisesRegex(ValueError, "filter"):
            list(jobs(self.form))

    def test_seed_overflow(self):
        self.cfg["A"]["Seed"] = 2**31 - 1
        with self.assertRaisesRegex(ValueError, "Seed"):
            list(jobs(self.form))


class Commands(unittest.TestCase):
    def command(self, *args):
        with patch("sys.argv", ["experiment.py", *map(str, args)]):
            return experiment.execute(experiment.arguments())

    def test_shared_library(self):
        with tempfile.TemporaryDirectory() as tmp:
            with patch("lab.LIBRARY", Path(tmp) / "decks.json"):
                self.command("save-deck", "Deck", "a")
                with self.assertRaisesRegex(ValueError, "exists"):
                    self.command("save-deck", "Deck", "b")
                self.assertEqual(self.command("decks"), ({"decks": {"Deck": "a"}}, 0))
                self.command("save-deck", "Deck", "b", "--replace")
                self.assertEqual(self.command("decks")[0]["decks"]["Deck"], "b")

    def test_export_preserves_original(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp)
            data = b"game,split\r\n1,train\r\n"
            (path / "statistics.csv").write_bytes(data)
            target = path / "export.csv"
            self.command("csv", path, target)
            with self.assertRaises(FileExistsError):
                self.command("csv", path, target)
            self.assertEqual(target.read_bytes(), data)


if __name__ == "__main__":
    unittest.main()
