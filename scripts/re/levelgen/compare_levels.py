"""Compares two files of LevelComparisonPoe2Tests: the levels before and after a change of the level generator.

    python scripts/re/levelgen/compare_levels.py before.tsv after.tsv

Prints the levels where anything but the objects' fixed heights differs, with what differs, and the fixed heights that changed by
object type. Exit code 1 when a level differs, is missing or no longer generates; changed heights alone give 0 and are to be read.
"""
import collections
import sys


def load(path):
    names, levels, heights = [], {}, collections.defaultdict(list)
    with open(path, encoding="utf-8-sig") as f:
        for line in f:
            kind, *rest = line.rstrip("\n").split("\t")
            if kind == "H":
                heights[tuple(rest[:-1])].append(float(rest[-1]))
            elif rest[1] == "seed":
                names = rest[2:]
            else:
                levels[rest[0], rest[1]] = rest[2:]
    return names, levels, heights


def compare(before, after):
    """(the lines about levels that differ, the changed heights by type, how many heights are equal)"""
    names, old, old_heights = before
    _, new, new_heights = after
    lines = []
    for key in sorted(old.keys() | new.keys()):
        a, b = old.get(key), new.get(key)
        if a == b:
            continue
        if a is None or b is None:
            what = "only " + ("after" if a is None else "before")
        elif len(a) != len(b) or len(a) == 1:
            what = f"{a[0]} -> {b[0]}"
        else:
            what = ", ".join(n for n, x, y in zip(names, a, b) if x != y)
        lines.append(f"{key[0]} seed {key[1]}: {what}")
    changed, same = collections.defaultdict(list), 0
    for key in old_heights.keys() & new_heights.keys():
        for x, y in zip(sorted(old_heights[key]), sorted(new_heights[key])):
            if abs(x - y) > 0.01:
                changed[key[2]].append((key[0], x, y))
            else:
                same += 1
    return lines, changed, same


def main(argv):
    if len(argv) != 2:
        raise SystemExit(__doc__)
    before, after = load(argv[0]), load(argv[1])
    lines, changed, same = compare(before, after)
    print(f"{len(before[1])} levels before, {len(after[1])} after, {len(lines)} differ")
    print("\n".join(lines))
    print(f"fixed heights: {same} equal, {sum(map(len, changed.values()))} changed")
    for name, rows in sorted(changed.items(), key=lambda c: -len(c[1])):
        area, x, y = rows[0]
        print(f"  {len(rows)} {name} in {', '.join(sorted({r[0] for r in rows}))}; first: {area} {x:g} -> {y:g}")
    return 1 if lines else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
