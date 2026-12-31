"""The three pinned data files: data/pinned/{uniques,mtx-bundles,mystery-boxes}.json, the same for everybody.

They are not made from the game alone: uniques.json also reads poe2db, and the other two the shop catalogue a client
last downloaded (its sale prices too). Made on every PC they would differ, so one checked copy per client build is in
the repository. It is the only game data that is; everything else is made from the own installation (install_data.py,
which puts these three into each stage).

    python -B scripts/re/poe2/pinned.py              are they whole, and for the supported build?
    python -B scripts/re/poe2/pinned.py install      put them into data/poe2, without making the other data again
    python -B scripts/re/poe2/pinned.py renew        compare the own data/poe2 with them, by entry; writes nothing
    python -B scripts/re/poe2/pinned.py renew --write  take the own files as the new pinned ones

Renew them for a new client build, or when an entry is wrong: run uniques.py, mtx.py and mystery_boxes.py, read what
"renew" lists, and only then write. A change on poe2db or a sale in the shop is no reason by itself.
"""
import argparse
import hashlib
import json
from pathlib import Path
import shutil

REPO = Path(__file__).resolve().parents[3]
PINNED = REPO / "data/pinned"
NAMES = ("uniques.json", "mtx-bundles.json", "mystery-boxes.json")
AGAIN = "Get the files of data/pinned again from the repository (git checkout -- data/pinned)."


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def check(build, folder=None):
    """Exits when a pinned file is missing, was changed, or was made for another client build."""
    folder = folder or PINNED
    try:
        listed = json.loads((folder / "pinned.json").read_text(encoding="utf-8"))
        made, files = listed["steamBuild"], listed["files"]
    except (OSError, ValueError, KeyError, TypeError) as exc:
        raise SystemExit(f"{folder / 'pinned.json'} cannot be read: {exc}. {AGAIN}") from None
    if made != build:
        raise SystemExit(f"The files in {folder} are for Steam build {made}, not {build}. See the head of scripts/re/poe2/pinned.py.")
    for name in NAMES:
        if not (folder / name).is_file() or sha256(folder / name) != files.get(name):
            raise SystemExit(f"{folder / name} is missing or was changed. {AGAIN}")


def put(data, build, folder=None):
    """Copies the checked files to poe2/ of a data folder. Returns their names there."""
    folder = folder or PINNED
    check(build, folder)
    (data / "poe2").mkdir(parents=True, exist_ok=True)
    for name in NAMES:
        shutil.copyfile(folder / name, data / "poe2" / name)
    return [f"poe2/{name}" for name in NAMES]


def install(data, build, folder=None):
    """put() for a data folder in use: its stage.json, which the Gateway compares at the start, learns the new files."""
    stamp = data / "poe2/stage.json"
    if not stamp.is_file():
        raise SystemExit(f"No {stamp}: make the game data first (Agents/Setup.md, step 4). That puts these files in place too.")
    made = json.loads(stamp.read_text(encoding="utf-8"))
    if made.get("steamBuild") != build:
        raise SystemExit(f"The data in {data} are for Steam build {made.get('steamBuild')}, not {build}. Make them again (Agents/Setup.md, step 4).")
    for name in put(data, build, folder):
        made["files"][name] = sha256(data / name)
    stamp.write_text(json.dumps(made, indent=1) + "\n", encoding="utf-8")


def entries(path):
    return {row.get("id") or row["name"]: row for row in json.loads(path.read_text(encoding="utf-8"))}


def in_order(value):
    """The same value with its lists sorted: the shop catalogue changes the order of a bundle's parts from day to day."""
    if isinstance(value, dict):
        return {key: in_order(part) for key, part in value.items()}
    return sorted((in_order(part) for part in value), key=lambda part: json.dumps(part, sort_keys=True)) if isinstance(value, list) else value


def differences(old, new):
    """What another copy of a file changes, one line for each entry."""
    before, after = entries(old), entries(new)
    lines = [f"new: {key}" for key in after if key not in before] + [f"GONE: {key}" for key in before if key not in after]
    for key in before.keys() & after.keys():
        fields = [f for f in sorted(before[key].keys() | after[key].keys()) if in_order(before[key].get(f)) != in_order(after[key].get(f))]
        if fields:
            lines.append(f"changed: {key}: " + ", ".join(
                f"{f} {before[key].get(f)} -> {after[key].get(f)}" if not isinstance(before[key].get(f), (list, dict)) else f for f in fields))
    return sorted(lines)


def renew(data, build, write, folder=None):
    folder = folder or PINNED
    missing = [name for name in NAMES if not (data / "poe2" / name).is_file()]
    if missing:
        raise SystemExit(f"Not in {data / 'poe2'}: {', '.join(missing)}. uniques.py, mtx.py and mystery_boxes.py write them.")
    for name in NAMES:
        new = data / "poe2" / name
        lines = differences(folder / name, new) if (folder / name).is_file() else ["all of it is new"]
        print(f"{name}: {len(lines)} differences", *lines, sep="\n  ")
        if write:
            folder.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(new, folder / name)
    if write:
        listed = {"steamBuild": build, "files": {name: sha256(folder / name) for name in NAMES}}
        (folder / "pinned.json").write_bytes((json.dumps(listed, indent=1) + "\n").encode())
        print(f"Written to {folder}. Name the reason in the commit.")


def main(argv=None):
    from install_data import BUILD
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("what", nargs="?", default="check", choices=("check", "install", "renew"))
    parser.add_argument("--write", action="store_true", help="with renew: take the own files as the pinned ones")
    parser.add_argument("--data", type=Path, default=REPO / "data", help="another data folder than data/")
    args = parser.parse_args(argv)
    if args.write and args.what != "renew":
        parser.error("--write belongs to renew")
    if args.what == "renew":
        return renew(args.data, BUILD, args.write)
    if args.what == "install":
        install(args.data, BUILD)
        return print(f"In place in {args.data / 'poe2'}. Start the servers again.")
    check(BUILD)
    print(f"The {len(NAMES)} pinned files are whole and for Steam build {BUILD}.")


if __name__ == "__main__":
    main()
