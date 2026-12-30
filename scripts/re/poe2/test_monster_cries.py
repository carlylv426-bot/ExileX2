import unittest

import monster_cries


class Cries(unittest.TestCase):
    def test_a_variety_has_its_row_its_chances_and_its_lines(self):
        audio = [{"_3": 0.0, "_4": 0.75, "OGGFiles": []}, {"_3": 0.25, "_4": 0.30000001192092896, "OGGFiles": ["a", "b"]}]
        varieties = [{"Id": "B", "AggroAudio": 1}, {"Id": "Silent", "AggroAudio": None}, {"Id": "A", "AggroAudio": 0}]
        self.assertEqual({"A": [0, 0.75, 0.0, 0], "B": [1, 0.3, 0.25, 2]}, monster_cries.cries(varieties, audio))


if __name__ == "__main__":
    unittest.main()
