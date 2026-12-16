"""Run with the finished bundle on PYTHONPATH. No matches are started."""

import unittest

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

    def test_seed_overflow(self):
        self.cfg["A"]["Seed"] = 2**31 - 1
        with self.assertRaisesRegex(ValueError, "Seed"):
            list(jobs(self.form))


if __name__ == "__main__":
    unittest.main()
