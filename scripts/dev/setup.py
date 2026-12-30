#!/usr/bin/env python3
"""Set up a checkout of ExileX2 step by step, for a person or an AI agent.

    python -B scripts/dev/setup.py            what is there, what is missing, what comes next (changes nothing)
    python -B scripts/dev/setup.py build      restore and build the server
    python -B scripts/dev/setup.py test       the three test suites; needs no game
    python -B scripts/dev/setup.py data       make the game data from your own copy of the game (required for the servers, and after every update)

It installs no programs, never writes to the game's folder and never starts the game. The guide is Agents/Setup.md.
"""
import argparse
import os
import re
import shutil
import subprocess
import sys
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
STAGE = "artifacts/poe2-setup"
SUITES = ("Core", "Data", "Gateway")
# What each program is for, and how to get it on Windows. Ask before you install anything.
GET = {
    "git": "winget install --id Git.Git -e",
    "dotnet": "winget install --id Microsoft.DotNet.SDK.10 -e",
    "node": "winget install --id OpenJS.NodeJS.LTS -e",
    "gh": "winget install --id GitHub.cli -e",
}


def said(*command):
    """What a program answers, or None when it is not there or fails."""
    path = shutil.which(command[0])
    if not path:
        return None
    try:
        done = subprocess.run([path, *command[1:]], capture_output=True, encoding="utf-8", errors="replace", timeout=60, cwd=ROOT)
    except (OSError, subprocess.SubprocessError):
        return None
    return (done.stdout + done.stderr).strip() if done.returncode == 0 else None


def run(*command, **more):
    print("> " + " ".join(str(c) for c in command), flush=True)
    path = shutil.which(command[0]) or command[0]
    code = subprocess.run([path, *map(str, command[1:])], cwd=ROOT, **more).returncode
    if code:
        raise SystemExit(f"STOPPED: this step failed (exit code {code}). Read its last lines above before you go on.")


def built():
    return (ROOT / "src/GameServer.Gateway/bin/Release/net10.0/GameServer.Gateway.dll").is_file()


def client():
    """The answer of the data generator about the installed game: (ready or not, text). Missing tools of our own do not count."""
    done = subprocess.run([sys.executable, "-B", "scripts/re/poe2/install_data.py", "--check"], cwd=ROOT, capture_output=True,
                          encoding="utf-8", errors="replace")
    lines = [line for line in (done.stdout + done.stderr).splitlines() if line.strip()]
    ours = ("SteamDump.exe", "LevelGen.exe", "ooz-wasm")
    real = [line for line in lines if not any(name in line for name in ours)]
    return (done.returncode == 0 or not real), " ".join(real)


def server_runs():
    if os.name != "nt":
        return bool(said("pgrep", "-f", "GameServer.(Auth|Gateway)"))
    listing = said("tasklist", "/FO", "CSV", "/NH") or ""
    return any(f"GameServer.{name}.exe" in listing for name in ("Auth", "Gateway"))


def check():
    rows = []   # (needed for, good, what)
    rows.append(("build", sys.version_info >= (3, 11), f"Python {sys.version.split()[0]} (3.11 or newer)"))
    sdks = said("dotnet", "--list-sdks") or ""
    rows.append(("build", bool(re.search(r"^10\.", sdks, re.M)), ".NET 10 SDK" + ("" if re.search(r"^10\.", sdks, re.M) else f"; get it: {GET['dotnet']}")))
    rows.append(("build", bool(said("git", "--version")), "Git" + ("" if shutil.which("git") else f"; get it: {GET['git']}")))
    node = shutil.which("node") and shutil.which("npm")
    rows.append(("data", bool(node), "Node.js with npm" + ("" if node else f"; get it: {GET['node']}")))
    ok, text = client()
    rows.append(("data", ok, "the game, Steam build 27643583" + ("" if ok else f": {text or 'not found'} See Agents/ClientBuild.md.")))
    signed = said("gh", "auth", "status") is not None
    how = "your person runs: gh auth login" if shutil.which("gh") else f"get it: {GET['gh']}, then your person runs: gh auth login"
    rows.append(("tasks", signed, "GitHub CLI, signed in" + ("" if signed else "; " + how)))
    for need, good, what in rows:
        print(f"{'ok     ' if good else 'MISSING'}  {need:<6} {what}")
    lacks = {need for need, good, _ in rows if not good}
    data = (ROOT / "data/poe2/stage.json").is_file()
    print(f"{'ok     ' if built() else 'to do  '}  build  the server is built")
    print(f"{'ok     ' if data else 'to do  '}  data   the game data are made")
    if "build" in lacks:
        print("\nNEXT: install what is missing for 'build', then run this again.")
        return 1
    if not built():
        print("\nNEXT: python -B scripts/dev/setup.py build")
    elif not data and "data" not in lacks:
        print("\nNEXT: python -B scripts/dev/setup.py test, then: python -B scripts/dev/setup.py data")
    elif not data:
        print("\nNEXT: python -B scripts/dev/setup.py test. You can work on the code without the game. For real maps: Agents/ClientBuild.md says how to get our version of it.")
    else:
        print("\nREADY. Pick a task: Agents/roadmap/START.md")
    return 0


def build():
    run("dotnet", "build", "GameServer.slnx", "-c", "Release", "--nologo", "-v", "q")
    print("BUILT. NEXT: python -B scripts/dev/setup.py test")


def test():
    if not built():
        raise SystemExit("Build first: python -B scripts/dev/setup.py build")
    clean = {k: v for k, v in os.environ.items() if k not in ("LE2_STAGE", "LE2_LATER_SEEDS", "LE2_LATER_AREAS", "Game_POE2_BUILD")}
    bad = []
    for suite in SUITES:
        print(f"> suite {suite}", flush=True)
        if subprocess.run([shutil.which("dotnet"), "test", f"tests/GameServer.{suite}.Tests", "-c", "Release", "--no-build", "--nologo"],
                          cwd=ROOT, env=clean).returncode:
            bad.append(suite)
    if bad:
        raise SystemExit("RED: " + ", ".join(bad) + ". Report which tests fail and why; do not change or skip a test to get past it.")
    print("GREEN. Tests that need game data say 'skipped'; that is right at this point.")


def data(bundles):
    if server_runs():
        raise SystemExit("A server is running. Stop Auth and Gateway first; the data are read while they run.")
    if bundles:
        os.environ["POE2_BUNDLES"] = str(Path(bundles).resolve())
    ok, text = client()
    if not ok:
        raise SystemExit(f"The game is not ready: {text} See Agents/ClientBuild.md.")
    if not (shutil.which("node") and shutil.which("npm")):
        raise SystemExit(f"Node.js with npm is missing. Get it: {GET['node']}")
    run("dotnet", "build", "scripts/re/poe2/steamdump/SteamDump.csproj", "-c", "Release", "--nologo", "-v", "q")
    run("dotnet", "build", "scripts/re/levelgen/LevelGen.csproj", "-c", "Release", "--nologo", "-v", "q")
    run("npm", "ci", "--prefix", "Tools/ooz", "--ignore-scripts", "--no-audit", "--no-fund")
    stage = ROOT / STAGE
    if stage.exists():
        shutil.rmtree(stage)     # only ever written by this script
    run(sys.executable, "-B", "scripts/re/poe2/install_data.py", "--stage", STAGE, "--later-acts", "--endgame", "--client-tables", "--late-bosses")
    run(sys.executable, "-B", "scripts/re/poe2/install_data.py", "--verify", STAGE)
    install(stage / "data", ROOT / "data", ROOT / "data-before" / datetime.now().strftime("%Y%m%d-%H%M%S"))
    if not (ROOT / "data/poe2/uniques.json").is_file():
        print("Unique items: data/poe2/uniques.json is not made from the game. Without it no unique item is known and more than a dozen tests are red.\n"
              "It loads one page for each unique from a public website, so ask your person, then: python -B scripts/re/poe2/uniques.py")
    print("DATA READY. NEXT: start the servers or pick a task, see Agents/Setup.md.")


def install(new, live, before):
    """Copies the new files over the live folder. Characters, keys and everything else in it stay; what was there is kept in `before`."""
    if (live / "poe2").is_dir() or (live / "saves.db").is_file():
        shutil.copytree(live, before)
        print(f"The old data folder is kept in {before.relative_to(before.parents[1])}.")
    shutil.copytree(new, live, dirs_exist_ok=True)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter, allow_abbrev=False)
    parser.add_argument("step", nargs="?", default="check", choices=("check", "build", "test", "data"))
    parser.add_argument("--bundles", help="The game's Bundles2 folder, when Steam is in another place.")
    args = parser.parse_args(argv)
    return {"check": check, "build": build, "test": test, "data": lambda: data(args.bundles)}[args.step]() or 0


if __name__ == "__main__":
    sys.exit(main())
