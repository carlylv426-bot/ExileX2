"""data/poe2/monster-cries.json: how a monster cries out when it goes for the player, for World/Poe2MonsterCries.

MonsterVarieties.AggroAudio names a row of MonsterAggroAudio: a sound (Audio), spoken lines (OGGFiles) and two shares:

- _4, the chance of a cry. Counted on the official server (29 Dec 2026, 1.0.1): the Cave Dwellers (0.5) cried with 26 of 49 first orders to
  attack her, the summoned Etched Beetles (0.75) with 19 of 29;
- _3, how often a cry is one of the lines instead of the sound. Read from the table, no such monster was recorded: all 78 rows with lines
  have one, and the only 1.0 is the row whose sound is no cry but a mere attack's (GemlingLieutenantBrute).

- varieties: per MonsterVarieties Id [row, chance, share of lines, number of lines].

Run: POE2_BUNDLES=... python scripts/re/poe2/monster_cries.py [output]
"""
import json
import os
import sys

import dat

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT = os.path.join(REPO, "data", "poe2", "monster-cries.json")


def cries(varieties, audio):
    out = {}
    for v in varieties:
        row = v["AggroAudio"]
        if row is None:
            continue
        a = audio[row]
        out[v["Id"]] = [row, round(a["_4"], 4), round(a["_3"], 4), len(a["OGGFiles"] or [])]
    return dict(sorted(out.items()))


def main(out=OUT):
    found = cries(dat.table("MonsterVarieties"), dat.table("MonsterAggroAudio"))
    os.makedirs(os.path.dirname(out), exist_ok=True)
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write('{"varieties": {\n' + ",\n".join(f" {json.dumps(k)}: {json.dumps(v)}" for k, v in found.items()) + "\n}}\n")
    print(f"{len(found)} varieties that cry -> {out}", file=sys.stderr)


if __name__ == "__main__":
    main(*sys.argv[1:])
