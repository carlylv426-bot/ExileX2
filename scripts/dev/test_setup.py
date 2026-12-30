import tempfile
import unittest
from pathlib import Path
from unittest import mock

import setup


class Setup(unittest.TestCase):
    def test_new_data_never_take_a_character_or_a_key(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            new, live, before = root / "stage/data", root / "data", root / "data-before/1"
            for path, text in ((new / "poe2/gems.json", "new"), (live / "poe2/gems.json", "old"), (live / "poe2/uniques.json", "mine"),
                               (live / "saves.db", "characters"), (live / "login-keys.json", "keys")):
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text(text)
            setup.install(new, live, before)
            now = {p.relative_to(live).as_posix(): p.read_text() for p in live.rglob("*") if p.is_file()}
            self.assertEqual(now, {"poe2/gems.json": "new", "poe2/uniques.json": "mine", "saves.db": "characters", "login-keys.json": "keys"})
            self.assertEqual((before / "poe2/gems.json").read_text(), "old")
            self.assertEqual((before / "saves.db").read_text(), "characters")

    def test_a_running_server_stops_the_data_step_before_anything_is_done(self):
        with mock.patch.object(setup, "server_runs", return_value=True), mock.patch.object(setup, "run") as run:
            with self.assertRaises(SystemExit):
                setup.data(None)
            run.assert_not_called()

    def test_a_wrong_client_stops_the_data_step(self):
        with mock.patch.object(setup, "server_runs", return_value=False), mock.patch.object(setup, "client", return_value=(False, "another build")), \
                mock.patch.object(setup, "run") as run:
            with self.assertRaisesRegex(SystemExit, "another build"):
                setup.data(None)
            run.assert_not_called()

    def test_our_own_missing_tools_are_no_fault_of_the_game(self):
        answer = mock.Mock(returncode=1, stdout="Missing x/SteamDump.exe. Run dotnet build\nMissing ooz-wasm. Run npm ci\n", stderr="")
        with mock.patch.object(setup.subprocess, "run", return_value=answer):
            self.assertEqual(setup.client(), (True, ""))
        answer.stdout += "No _.index.bin in C:/x. Set --bundles\n"
        with mock.patch.object(setup.subprocess, "run", return_value=answer):
            self.assertFalse(setup.client()[0])

    def test_a_failed_step_ends_the_setup(self):
        with mock.patch.object(setup.subprocess, "run", return_value=mock.Mock(returncode=3)), self.assertRaisesRegex(SystemExit, "exit code 3"):
            setup.run("git", "x")


if __name__ == "__main__":
    unittest.main()
