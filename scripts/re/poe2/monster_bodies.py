"""Writes data/poe2/monster-bodies.json: which monster varieties the client gives no body, or a body and a drawing by their shared states
(PORTING-POE2.md, "Bodies in the player's way").

    python scripts/re/poe2/monster_bodies.py ["<Path of Exile 2>/Bundles2"]

Read from the .ot chain a variety is built from (monster_varieties.load_varieties, parents first):
- `blocking` of Positioned: false for a flying or an unreal one (Clones, the Goblin Giant, the daemons). Left out when true, as Monster.ot has it;
- `states`: [state, value, "body" or "drawn", true or false, "both", "create" or "change"] from the handlers `on_or_create_state_<state>_<value>`,
  `create_state_...` and `on_state_...` that call MakeCollidable, RemoveCollidability (also ...WithSubobjects), EnableRendering or DisableRendering:
  VolatileBeetle.ot's `on_or_create_state_collidable_0 = { RemoveCollidability(); }` is ["collidable", 0, "body", false, "both"]. In the order of the
  files. `on_construction_complete = { If( GetState( s ) == v, (){ RemoveCollidability(); } ); }` is a "create", too;
- `starts`: the values other than 0 that define_shared_state gives these states: what the server must send (LandmarkRareBase.ot: lr_collidable = 1).
A handler with a condition (BossBase.ot's bb_visible and bb_collidable, for use_shared_skill_events 1 alone), and one of an animation's event, of a
Transitionable or of a function, is left out and named on stderr.
A variety with neither is not in the file. Files as in monster_emerge.py."""
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.dirname(HERE))
_argv, sys.argv = sys.argv, sys.argv[:1]
import monster_varieties as mv  # noqa: E402
import ot_components  # noqa: E402
import dat  # noqa: E402
import variety_files  # noqa: E402
sys.argv = _argv
if len(sys.argv) > 1:
    mv.BUNDLES = sys.argv[1]
elif os.environ.get("POE2_BUNDLES"):
    mv.BUNDLES = os.environ["POE2_BUNDLES"]

OUT = os.environ.get("POE2_BODIES_OUT") or os.path.join(mv.REPO, "data", "poe2", "monster-bodies.json")
CALLS = {"MakeCollidable": ("body", True), "RemoveCollidability": ("body", False), "RemoveCollidabilityWithSubobjects": ("body", False),
         "EnableRendering": ("drawn", True), "DisableRendering": ("drawn", False)}
CALL = re.compile(r"(?<![\w.])(" + "|".join(sorted(CALLS, key=len, reverse=True)) + r")\s*\(")
HANDLER = re.compile(r"\b([A-Za-z_]\w*)\s*=\s*(?=[{\"'])")
STATE = re.compile(r"(on_or_create|create|on)_state_(\w+?)_(\d+)")
WHEN = {"on_or_create": "both", "create": "create", "on": "change"}
ASKS = re.compile(r"\bIf\s*\(\s*GetState\s*\(\s*(\w+)\s*\)\s*==\s*(\d+)\s*[,)]", re.I)


def handlers(text):
    """(name, script on one line) of every `name = { ... }` or `name = "..."`, in the file's order."""
    for m in HANDLER.finditer(text):
        i = m.end()
        if text[i] in "\"'":
            j = text.find(text[i], i + 1)
        else:
            depth, j = 0, i
            while j < len(text):
                depth += {"{": 1, "}": -1}.get(text[j], 0)
                if not depth:
                    break
                j += 1
        yield m[1], " ".join(text[i + 1:j].split())


def rules(text):
    """-> ([state, value, what, on, when], ...), [left out]"""
    out, left = [], []
    for name, script in handlers(ot_components.without_comments(text)):
        calls = {CALLS[c] for c in CALL.findall(script)}
        if not calls:
            continue
        state, asks = STATE.fullmatch(name), ASKS.findall(script)
        if name == "on_construction_complete" and len(asks) == 1:
            state, asks = ("create", *asks[0]), []
        elif state:
            state = state.groups()
        for what in ("body", "drawn"):
            on = {v for w, v in calls if w == what}
            if len(on) == 1 and state and not asks:
                out.append([state[1], int(state[2]), what, on.pop(), WHEN[state[0]]])
            elif on:
                left.append(f"{name} ({what})")
    return out, left


def main():
    rows = variety_files.load()
    table = mv.varieties()
    wanted = [r for r in rows if r["id"] in table]
    files = mv.load_varieties([r["id"] for r in wanted], dat.table("MonsterVarieties"))
    read, out, left = {}, {}, {}
    for r in wanted:
        merged = ot_components.merge(r["id"], files, {})
        entry, states = {}, set(r.get("sharedStates") or [])
        blocking = None
        for path in merged["chain"]:
            blocking = (files[path]["positioned"].get("blocking") if path in files else None) or blocking
            if path not in read:
                read[path] = rules(mv.read_text(path + ".ot") or "")
            for rule in read[path][0]:
                if rule[0] in states and rule not in entry.get("states", []):
                    entry.setdefault("states", []).append(rule)
            for name in read[path][1]:
                left.setdefault(f"{path}: {name}", []).append(r["id"])
        if str(blocking).lower() == "false":
            entry["blocking"] = False
        ruled = {rule[0] for rule in entry.get("states", [])}
        if starts := {name: value for name, value in merged["shared_states"] if value and name in ruled}:
            entry["starts"] = starts
        if entry:
            out[r["id"]] = entry
    with open(OUT, "w", encoding="utf-8") as f:
        f.write("{\n" + ",\n".join(f" {json.dumps(k)}: {json.dumps(v)}" for k, v in sorted(out.items())) + "\n}\n")
    for name, ids in sorted(left.items()):
        print(f"left out: {name} ({len(ids)} varieties)", file=sys.stderr)
    print(f"{len(out)} of {len(wanted)} varieties ({sum('blocking' in e for e in out.values())} without a body) -> {OUT}", file=sys.stderr)


if __name__ == "__main__":
    main()
