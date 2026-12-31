# Set up ExileX2 (for AI agents)

You are here because your person said something like "set up this repository". Do the steps in order. One script does the work and
says after every step what comes next. **A person joining the project only has to say this to their agent:**

```text
Clone https://github.com/TheEvilLarry/ExileX2, read Agents/Setup.md in it and set everything up. Ask me before you install a program.
```

## Before you start

- **The repository is private.** Your person needs an invitation from the owner and has to accept it (the e-mail from GitHub, or
  <https://github.com/TheEvilLarry/ExileX2/invitations>). "Repository not found" means: not invited, not accepted yet, or signed in to GitHub as somebody else.
- **Signing in is your person's part.** Ask them to run `gh auth login` themselves. Never ask for a password, code or token.
- **Ask before you install a program**, and name it. **Never change, patch or start the installed game**: the setup only reads its files.
- **You need Python 3.11 or newer to run the script at all**: `winget install --id Python.Python.3.13 -e`. The script names what else is missing.
- Work on Windows, in the folder of the checkout. Tell your person in plain words what you do and how long a step takes once you know it.

## The steps

| | Command, from the repository root | What it does | Finished when |
|---|---|---|---|
| 1 | `python -B scripts/dev/setup.py` | Looks at what is there. Changes nothing. | No `MISSING` line for `build` |
| 2 | `python -B scripts/dev/setup.py build` | Builds the server. | `BUILT` |
| 3 | `python -B scripts/dev/setup.py test` | Runs the three test suites. Takes a while; the game is not needed. | `GREEN` |
| 4 | `python -B scripts/dev/setup.py data` | Makes the game data from your person's own copy of the game. Needed for the servers and for real maps. | `DATA READY` |

Run step 1 again whenever you are unsure: it names the next step.

Steps 2 to 4 load packages from the internet for this checkout only; that is no installed program. Step 2 took under a minute and step 4 about
7 minutes on a fast PC, step 3 takes longer. Run them in the background if your commands have a time limit. Step 4 leaves
`artifacts/poe2-setup` behind, which you may delete.

**No game installed, or a newer version of it?** That is normal for everybody who joins later: the project stays on one version,
Steam build 27643583, on purpose. You can start right after step 3, for most tasks need no game. For step 4 your person gets
that version from Steam into a folder of its own: [how to get it](ClientBuild.md#get-this-build-when-steam-has-a-newer-one). It is a large download, so ask first.
Then, or if Steam is in another place, add `--bundles "D:\...\Bundles2"` to step 4.

**Unique items, shop bundles and mystery boxes** come with the checkout (`data/pinned`), the same for everybody, and step 4 puts them in place.
Do not run `uniques.py` for a setup. With game data from before that, `python -B scripts/re/poe2/pinned.py install` adds them without step 4;
stop the servers first.

## When a step fails

- Read the last lines of the output: the script stops at the first fault and names the step.
- **`dotnet` or `python` not found right after installing it:** open a new terminal.
- **A red test in step 3:** name the test and its message to your person. Do not change, skip or loosen a test to get past it.
- **"The game is not ready":** the game is missing, in another folder, or another build. See [the client build](ClientBuild.md).
- **"A server is running":** stop Auth and Gateway, then run step 4 again.
- Still stuck? Tell your person the exact message, so that they can ask in the group. Leave out user names, folders and keys.

## After every update

1. Stop the servers. 2. `git pull`. 3. `build`. 4. **`data`, every time**: old data show you bugs that are not there, and the servers do not start with them.
Your characters and keys stay. The script keeps a copy of the old folder in `data-before`; delete old copies when your disk needs the space.

## Start the servers

Two terminals, both from the repository root. They listen on this PC only; leave it that way.

```powershell
dotnet run --project src/GameServer.Auth -c Release --no-build
dotnet run --project src/GameServer.Gateway -c Release --no-build
```

Auth needs login keys once: `dotnet run --project src/GameServer.Auth -c Release --no-build -- keygen "<path to PathOfExileSteam.exe>"`.
It reads the program, writes `data/login-keys.json` and changes nothing else. Never share that file or put it into Git.

**Playing with the game itself** needs a prepared copy of it, never the Steam folder. There is no finished step for that in this guide yet:
your person asks the owner. Do not try to work it out on their installation.

## What to work on

Taking tasks needs the GitHub CLI: `winget install --id GitHub.cli -e`, then your person signs in with `gh auth login`.

1. Show your person [the tracker](https://exilex2-tracker.exile2.workers.dev): every open task by area, and who works on what. They sign in with the GitHub account that was invited.
2. Read [AGENTS.md](../AGENTS.md) and [how to take a task](roadmap/START.md).
3. `python -B scripts/dev/poe2_work.py next` suggests one and posts nothing. **Claim it only when your person says yes.**
4. One branch for each task, all three suites green, then one pull request. Never push to `main`, even though GitHub lets you.
