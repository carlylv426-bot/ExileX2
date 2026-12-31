"""The pinned files are whole, reach every stage and a folder in use, and are renewed only on purpose."""
import contextlib
import io
import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
import install_data  # noqa: E402
import pinned  # noqa: E402

BUILD = install_data.BUILD


def quiet(call, *args):
    with contextlib.redirect_stdout(io.StringIO()) as out:
        call(*args)
    return out.getvalue()


class PinnedTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.data, self.folder = Path(temp.name) / "data", Path(temp.name) / "pinned"
        (self.data / "poe2").mkdir(parents=True)

    def own(self, cost=400, parts=("a", "b")):
        rows = {"uniques.json": [{"name": "Bramblejack", "gold": 1}], "mystery-boxes.json": [{"id": "Box", "prizes": []}],
                "mtx-bundles.json": [{"id": "Pack", "cost": cost, "parts": [{"id": p} for p in parts]}]}
        for name, value in rows.items():
            (self.data / "poe2" / name).write_text(json.dumps(value), encoding="utf-8")

    def renew(self, write=False):
        return quiet(pinned.renew, self.data, BUILD, write, self.folder)

    def test_the_repositorys_own_files_are_whole_and_for_the_supported_build(self):
        pinned.check(BUILD)
        for name in pinned.NAMES:
            self.assertGreater(len(pinned.entries(pinned.PINNED / name)), 0, name)

    def test_a_changed_or_missing_file_and_another_build_are_refused(self):
        self.own()
        self.renew(True)
        with self.assertRaisesRegex(SystemExit, "for Steam build 27643583, not 1"):
            pinned.check("1", self.folder)
        (self.folder / "uniques.json").write_bytes(b"[]")
        with self.assertRaisesRegex(SystemExit, "uniques.json is missing or was changed"):
            pinned.put(self.data, BUILD, self.folder)
        (self.folder / "uniques.json").unlink()
        with self.assertRaisesRegex(SystemExit, "uniques.json is missing or was changed"):
            pinned.check(BUILD, self.folder)
        (self.folder / "pinned.json").unlink()
        with self.assertRaisesRegex(SystemExit, "cannot be read"):
            pinned.check(BUILD, self.folder)

    def test_a_folder_in_use_gets_the_files_and_its_stamp_learns_them(self):
        with self.assertRaisesRegex(SystemExit, "make the game data first"):
            pinned.install(self.data, BUILD)
        stamp = self.data / "poe2/stage.json"
        stamp.write_text(json.dumps({"steamBuild": "1", "files": {}}))
        with self.assertRaisesRegex(SystemExit, "are for Steam build 1"):
            pinned.install(self.data, BUILD)
        stamp.write_text(json.dumps({"steamBuild": BUILD, "files": {"poe2/gems.json": "x"}}))
        (self.data / "saves.db").write_text("characters")
        pinned.install(self.data, BUILD)
        files = json.loads(stamp.read_text())["files"]
        self.assertEqual(files.pop("poe2/gems.json"), "x")
        self.assertEqual(files, {f"poe2/{name}": pinned.sha256(pinned.PINNED / name) for name in pinned.NAMES})
        self.assertEqual({name: pinned.sha256(self.data / name) for name in files}, files)
        self.assertEqual((self.data / "saves.db").read_text(), "characters")

    def test_renewing_tells_a_price_but_not_another_order_and_writes_only_when_asked(self):
        self.own()
        self.renew(True)
        before = pinned.sha256(self.folder / "mtx-bundles.json")
        self.own(parts=("b", "a"))
        self.assertIn("mtx-bundles.json: 0 differences", self.renew())
        self.own(cost=300)
        self.assertIn("changed: Pack: cost 400 -> 300", self.renew())
        self.assertEqual(pinned.sha256(self.folder / "mtx-bundles.json"), before)
        self.renew(True)
        self.assertNotEqual(pinned.sha256(self.folder / "mtx-bundles.json"), before)
        pinned.check(BUILD, self.folder)


if __name__ == "__main__":
    unittest.main()
