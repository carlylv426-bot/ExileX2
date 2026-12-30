import re
import unittest
from unittest import mock

import poe2_tracker as tracker


def task(ident, **more):
    row = dict(id=ident, title="Title of " + ident, priority="P1", kind="Regression", evidence="e", task="t", verify="v",
               files=["src/A.cs"], test="ATests", suite="Core", needs=[], done=False, proof="")
    return dict(row, **more)


def item(number, title, owner="someone", pull=False):
    return dict(number=number, title=title, user={"login": owner}, **({"pull_request": {}} if pull else {}))


TASKS = [task("SAVE-01", done=True, proof="seen"), task("SAVE-02", needs=["SAVE-01"], priority="P0"), task("SAVE-03", needs=["SAVE-02"]),
         task("ITEM-01"), task("ITEM-02", title="A | B <img> @team"), task("ITEM-03", kind="Live check")]


class Tracker(unittest.TestCase):
    def active(self, *items):
        with mock.patch.object(tracker, "fetch", return_value=list(items)):
            return tracker.tickets({t["id"] for t in TASKS})

    def test_states(self):
        rows = {t["id"]: t for t in TASKS}
        active = self.active(item(1, "[PoE2 claim] ITEM-01"), item(2, "[ITEM-02] Fix, also NOPE-99", pull=True), item(3, "Bug in SAVE-02"))
        self.assertEqual({i: tracker.state(r, rows, active) for i, r in rows.items()},
                         {"SAVE-01": "Done", "SAVE-02": "Ready", "SAVE-03": "Waiting", "ITEM-01": "Claimed", "ITEM-02": "In review", "ITEM-03": "Ready"})

    def test_all_pages_of_the_list_are_read(self):
        full = [item(n, "talk") for n in range(100)]
        with mock.patch.object(tracker, "fetch", side_effect=[full, [item(200, "[PoE2 claim] ITEM-01")]]):
            self.assertEqual(tracker.tickets({"ITEM-01"}), {"ITEM-01": [(200, False, "someone")]})

    def test_titles_of_tickets_never_reach_a_page(self):
        active = self.active(item(1, "[ITEM-01] <script>evil</script> @all", owner="x](http://evil)", pull=True))
        text = "".join(tracker.pages(TASKS, active, "0" * 40).values())
        self.assertNotIn("evil", text)
        self.assertIn("unknown", text)

    def test_text_of_a_task_cannot_break_the_table_or_notify(self):
        text = tracker.pages(TASKS, {}, "0" * 40)["ITEM.md"]
        self.assertIn("A \\| B &lt;img> &#64;team", text)
        self.assertNotIn("@team", text)

    def test_every_link_between_pages_leads_to_a_heading(self):
        import json
        from pathlib import Path
        real = json.loads((Path(tracker.__file__).resolve().parents[2] / tracker.work.TASKS).read_text(encoding="utf-8"))
        out = tracker.pages(real, {}, "0" * 40)
        there = {f"{name}#{h.lower()}" for name, text in out.items() for h in re.findall(r"^### (\S+)$", text, re.M)}
        self.assertEqual(len(there), len(real))
        self.assertLess(max(len(t.encode()) for t in out.values()), 500_000, "GitHub shows no longer Markdown page")
        roadmap = (Path(tracker.__file__).resolve().parents[2] / "Agents/Roadmap.md").read_text(encoding="utf-8")
        used = set(re.findall(r"\]\((\w+\.md#[\w-]+)\)", "".join(out.values()))) | set(re.findall(r"/blob/tracker/(\w+\.md#[\w-]+)", roadmap))
        self.assertGreater(len(used), 800)
        self.assertEqual(used - there, set())


if __name__ == "__main__":
    unittest.main()
