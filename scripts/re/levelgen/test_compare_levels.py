import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import compare_levels


class CompareLevelsTests(unittest.TestCase):
    HEAD = "L\tarea\tseed\tsize\twalk\n"

    def load(self, body):
        with tempfile.NamedTemporaryFile("w", suffix=".tsv", delete=False, encoding="utf-8") as f:
            f.write(self.HEAD + body)
        self.addCleanup(os.remove, f.name)
        return compare_levels.load(f.name)

    def test_a_changed_height_is_told_and_is_no_difference(self):
        a = self.load("L\tA\t1\t2x2\tff\nH\tA\t1\tDoor\troom\t3\t4\t-10\n")
        b = self.load("L\tA\t1\t2x2\tff\nH\tA\t1\tDoor\troom\t3\t4\t-20\n")
        self.assertEqual(([], {"Door": [("A", -10.0, -20.0)]}, 0), compare_levels.compare(a, b))

    def test_other_ground_a_stop_and_a_missing_level_are_differences(self):
        a = self.load("L\tA\t1\t2x2\tff\nL\tB\t1\t2x2\tff\nL\tC\t1\t2x2\tff\n")
        b = self.load("L\tA\t1\t2x2\t00\nL\tB\t1\tstops: X 1\n")
        self.assertEqual(["A seed 1: walk", "B seed 1: 2x2 -> stops: X 1", "C seed 1: only before"], compare_levels.compare(a, b)[0])


if __name__ == "__main__":
    unittest.main()
