#!/usr/bin/env python3
"""Write the PoE2 task tracker as Markdown pages, with the open claims and pull requests of the repository.

GitHub shows the pages to everybody who may read the repository, so the tracker needs no public web page. The workflow
.github/workflows/tracker.yml runs this after every change and publishes the result on the branch "tracker".
Issue and pull request titles are only searched for task IDs. Nothing in them is run, opened or copied.
"""
import argparse
import json
import os
import re
import sys
import urllib.request
from pathlib import Path

import poe2_work as work

GROUPS = {
    "SAVE": "Saves & recovery", "ITEM": "Items & crafting", "WORLD": "World & travel", "QUEST": "Campaign & quests",
    "SKILL": "Skills & supports", "COMBAT": "Combat & movement", "BUILD": "Passives & ascendancy", "BOSS": "Monsters & bosses",
    "TRADE": "Vendors & stash", "ATLAS": "Atlas & waystones", "CLIENT": "Client & compatibility",
    "PARTY": "Parties & shared areas", "LEAGUE": "Conquerors league",
}
STATES = ("Ready", "Claimed", "In review", "Waiting", "Done")
LOGIN = re.compile(r"[A-Za-z0-9](?:[A-Za-z0-9-]{0,38})(?:\[bot\])?")


def group(ident):
    return ident.split("-")[0]


def fetch(path):
    token = os.environ.get("GH_TOKEN") or os.environ.get("GITHUB_TOKEN")
    if not token:
        return json.loads(work.api(path))
    request = urllib.request.Request("https://api.github.com/" + path, headers={
        "Authorization": "Bearer " + token, "Accept": "application/vnd.github+json", "User-Agent": "poe2-tracker"})
    with urllib.request.urlopen(request, timeout=45) as answer:
        return json.load(answer)


def tickets(rows):
    """Every open claim and pull request that names a task: {ID: [(number, is a pull request, owner)]}."""
    found, page = {}, 1
    while True:
        batch = fetch(f"{work.API}/issues?state=open&sort=created&direction=asc&per_page=100&page={page}")
        for item in batch:
            pull, title = "pull_request" in item, item["title"]
            match = None if pull else work.CLAIM.match(title)
            ids = work.ID.findall(title.upper()) if pull else [match[1].upper()] if match else []
            owner = (item.get("user") or {}).get("login") or ""
            for ident in dict.fromkeys(ids):
                if ident in rows:
                    found.setdefault(ident, []).append((int(item["number"]), pull, owner if LOGIN.fullmatch(owner) else "unknown"))
        if len(batch) < 100:
            return found
        page += 1


def state(row, rows, active):
    if row["done"]:
        return "Done"
    named = active.get(row["id"], [])
    if any(pull for _, pull, _ in named):
        return "In review"
    if named:
        return "Claimed"
    return "Ready" if all(rows[n]["done"] for n in row["needs"]) else "Waiting"


def link(ident):
    return f"[{ident}]({group(ident)}.md#{ident.lower()})"


def cell(text):
    """Text of a task inside a table: one line, no column breaks, no tags, nobody notified."""
    return " ".join(text.split()).replace("|", "\\|").replace("<", "&lt;").replace("@", "&#64;")


def who(row, active):
    return ", ".join(f"[#{number}]({work.WEB}/{'pull' if pull else 'issues'}/{number}) {cell(owner)}"
                     for number, pull, owner in active.get(row["id"], []))


def note(row, rows, active, now):
    if now in ("Claimed", "In review"):
        return who(row, active)
    if now == "Waiting":
        return "needs " + ", ".join(link(n) for n in row["needs"] if not rows[n]["done"])
    return ""


def table(tasks, rows, active, states):
    lines = ["| Task | Priority | Type | Goal | State |", "|---|---|---|---|---|"]
    for row in sorted(tasks, key=lambda r: r["priority"]):
        now = states[row["id"]]
        more = note(row, rows, active, now)
        lines.append(f"| {link(row['id'])} | {row['priority']} | {row['kind']} | {cell(row['title'])} | {now}{': ' + more if more else ''} |")
    return lines


def details(row, rows, active, now):
    more = note(row, rows, active, now)
    lines = ["", f"### {row['id']}", "", f"**{cell(row['title'])}**", "",
             f"{row['priority']} · {row['kind']} · **{now}**{' · ' + more if more else ''}", "",
             f"- **What is known:** {cell(row['evidence'])}", f"- **To do:** {cell(row['task'])}", f"- **Finished when:** {cell(row['verify'])}"]
    if row["needs"]:
        lines.append("- **Needs first:** " + ", ".join(link(n) + (" (done)" if rows[n]["done"] else "") for n in row["needs"]))
    lines.append("- **Files:** " + ", ".join(f"[`{Path(f).name}`]({work.WEB}/blob/main/{f})" for f in row["files"]))
    lines.append(f"- **Test:** `dotnet test tests/GameServer.{row['suite']}.Tests --filter FullyQualifiedName~{row['test']}`")
    if row["done"]:
        lines.append(f"- **Proof:** {cell(row['proof'])}")
    elif now == "Ready":
        lines.append(f"- **Take it:** `python -B scripts/dev/poe2_work.py claim --id {row['id']}{' --include-live' if row['kind'] == 'Live check' else ''}`")
    return lines


def pages(tasks, active, sha):
    rows = {row["id"]: row for row in tasks}
    states = {ident: state(row, rows, active) for ident, row in rows.items()}
    groups = list(dict.fromkeys(group(ident) for ident in rows))
    count = lambda name, among: sum(states[r["id"]] == name for r in among)
    guide = f"{work.WEB}/blob/main/Agents/roadmap/START.md"
    foot = ["", f"Written from main {sha[:9]} by `scripts/dev/poe2_tracker.py`. Do not edit these pages; change "
                f"[tasks.json]({work.WEB}/blob/main/{work.TASKS}) instead."]
    top = ["# What to work on", "",
           f"**{count('Ready', tasks)} tasks are ready to take**, {count('Claimed', tasks)} are claimed, {count('In review', tasks)} are in review, "
           f"{count('Waiting', tasks)} wait for another task and {count('Done', tasks)} of {len(tasks)} are done.", "",
           f"New here? Pick an area, take a task that says **Ready**, and follow [how to take a task]({guide}). "
           "**P0** comes first: lost progress and things that stop you from playing. A **live check** needs the game itself.", "",
           "| Area | Ready | Claimed | In review | Waiting | Done |", "|---|---|---|---|---|---|"]
    out = {}
    for name in groups:
        mine = [r for r in tasks if group(r["id"]) == name]
        top.append(f"| [{GROUPS.get(name, name)}]({name}.md) | " + " | ".join(str(count(s, mine)) for s in STATES) + " |")
        page = [f"# {GROUPS.get(name, name)}", "", "[All areas](README.md)", ""]
        for heading, keep in (("Open", lambda s: s != "Done"), ("Done", lambda s: s == "Done")):
            some = [r for r in mine if keep(states[r["id"]])]
            if some:
                page += [f"## {heading}", "", *table(some, rows, active, states), ""]
        page.append("## Details")
        for row in mine:
            page += details(row, rows, active, states[row["id"]])
        out[name + ".md"] = "\n".join(page + foot) + "\n"
    busy = [r for r in tasks if states[r["id"]] in ("Claimed", "In review")]
    if busy:
        top += ["", "## Being worked on", "", *table(busy, rows, active, states)]
    first = [r for r in tasks if states[r["id"]] == "Ready" and r["priority"] == "P0"]
    if first:
        top += ["", "## Ready, most important first", "", *table(first, rows, active, states)]
    out["README.md"] = "\n".join(top + foot) + "\n"
    return out


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0], allow_abbrev=False)
    parser.add_argument("out", type=Path, help="Folder for the pages.")
    parser.add_argument("--sha", default="", help="The main revision the tasks come from.")
    parser.add_argument("--offline", action="store_true", help="Leave out claims and pull requests.")
    args = parser.parse_args(argv)
    tasks = json.loads((Path(__file__).resolve().parents[2] / work.TASKS).read_text(encoding="utf-8"))
    active = {} if args.offline else tickets({row["id"] for row in tasks})
    args.out.mkdir(parents=True, exist_ok=True)
    for name, text in pages(tasks, active, args.sha or "unknown").items():
        (args.out / name).write_text(text, encoding="utf-8", newline="\n")
    return 0


if __name__ == "__main__":
    sys.exit(main())
