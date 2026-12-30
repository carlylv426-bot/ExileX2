# ExileX2

A local C# server for **Path of Exile 2**, built with .NET 10. Everybody works on client **1.0.1, Steam build 27643583**, until the maintainers announce a move ([exact build](Agents/ClientBuild.md)). Start in Clearfell Encampment for testing, or opt into the Riverbank introduction and the Bloated Miller fight. The campaign and endgame are still in development.

[Latest source release](https://github.com/TheEvilLarry/ExileX2/releases/latest) · [Feature tracker](https://github.com/TheEvilLarry/ExileX2/tree/tracker) · [Build guide](Agents/GettingStarted.md) · [PoE2 data setup](Agents/docs/poe2-1.0.md#generate-a-private-trial-dataset)

## What you can test

| Area | Examples | Coverage |
| --- | --- | --- |
| Campaign | Earn Renly’s reward, leave camp, fight in Clearfell and return with loot. | [Routes and client observations](Agents/docs/poe2-1.0.md#run-the-clearfell-route) |
| Combat | Check hit timing, projectile chains, summons, dodge rolls and boss phases. | [Skills](Agents/docs/poe2-gem-requirements.md) · [Act 1 bosses](Agents/docs/poe2-act1-bosses.md) |
| Inventory | Move items between inventories, review a vendor offer and reconnect with a full backpack. | [Saves and trading](Agents/Status.md) |
| Endgame | Check a map’s objectives before spending a waystone and re-enter through a portal. | [Hub access](Agents/docs/poe2-endgame-unlock.md) · [Waystone recovery](Agents/docs/poe2-1.0.md#waystone-recovery) |

The [v1.0.6 release notes](Agents/releases/v1.0.6.md) cover gamepad bindings, stair travel, weapon quality and save fixes. Endgame is opt-in. A complete campaign playthrough and a live waystone run still need verification.

## New here?

Tell your AI agent this, and it does the rest ([the guide it follows](Agents/Setup.md)):

```text
Clone https://github.com/TheEvilLarry/ExileX2, read Agents/Setup.md in it and set everything up. Ask me before you install a program.
```

## Build and test

Install the **.NET 10 SDK** and run these commands from the repository root. The offline suite works without an installed game.

```powershell
dotnet build GameServer.slnx -c Release
dotnet test GameServer.slnx -c Release --no-build
```

**To test real maps**, follow the [private data guide](Agents/docs/poe2-1.0.md#generate-a-private-trial-dataset). It uses your own Steam installation, Python 3.11+ and Node.js. The map tests skip until you point `LE2_STAGE` at a matching dataset. They use simulated input.

### Updating

**Step 1 after every update: make the game data again. Required.** Auth and Gateway do not start with data older than they are, and name what is old. Stop both servers and run this from the repository root, in PowerShell ([more about it](Agents/docs/poe2-1.0.md#step-1-after-every-update-make-the-game-data-again-required)):

**The short way:** `python -B scripts/dev/setup.py data` does all of it and keeps your characters. By hand it is:

```powershell
dotnet build scripts/re/poe2/steamdump/SteamDump.csproj -c Release
dotnet build scripts/re/levelgen/LevelGen.csproj -c Release
npm ci --prefix Tools/ooz --ignore-scripts --no-audit --no-fund
Remove-Item artifacts/poe2-trial -Recurse -ErrorAction SilentlyContinue
python -B scripts/re/poe2/install_data.py --stage artifacts/poe2-trial --later-acts --endgame --client-tables --late-bosses
python -B scripts/re/poe2/install_data.py --verify artifacts/poe2-trial; if ($?) { robocopy data data-before /E; robocopy artifacts/poe2-trial/data data /E } else { 'NOT COPIED: the new data is not complete.' }
```

Copy the new files over your old `data/`, as the last line does when they are complete. Never delete or replace the folder: your characters, login keys and `uniques.json` are in it.

PoE2 1.0.1 is the only client the exporter, the tests and both servers accept, so leave `Game_POE2_BUILD` unset. Keep private data out of Git and bind local servers to loopback.

## Server mods

Put a mod in `mods/<Name>/<Name>.dll` under the Gateway's working folder. It loads within a few seconds, also while you play. Type `/mods` in game to list what loaded. A mod is C# code with the server's own rights, so install only what you trust. [Write your own](Agents/docs/modding.md), starting from [the sample](samples/HelloMod/HelloMod.cs).

## Pick up a task

1. Open the [tracker](https://github.com/TheEvilLarry/ExileX2/tree/tracker) and choose an available task. Each entry includes evidence, source files and acceptance checks.
2. Take it with the command shown at the task, or open an issue titled `[PoE2 claim] SKILL-01` with its ID. Put the task ID in your pull request title.
3. Include a reproducible check with the change. The tracker reads completion evidence from `main`.

For an AI assistant, use the prompt in the [queue guide](Agents/roadmap/START.md). With Python and the GitHub CLI signed in, preview the next assignment without posting anything.

```powershell
python -B scripts/dev/poe2_work.py next
```

[Contributor instructions](AGENTS.md) · [Roadmap](Agents/Roadmap.md) · [Technical notes](Agents/docs/README.md)

## Contributors

Thanks to [@keepprogress](https://github.com/keepprogress) for testing weapon quality and fixing stair travel, and [@liberodark](https://github.com/liberodark) for the PoE2 1.0.1 and gamepad work in v1.0.6.

Thanks to [@keepprogress](https://github.com/keepprogress), [@hoecakes](https://github.com/hoecakes) and [@Huey10086](https://github.com/Huey10086) for the v1.0.5 contributions, and [@mingyue8621](https://github.com/mingyue8621) for the [Riverbank start and click-to-move](https://github.com/TheEvilLarry/ExileX2/pull/10).

<details>
<summary>Project origins and earlier contributions</summary>

ExileX2 builds on the work of the [LocalExile contributors](https://github.com/LocalExile/LocalExile/graphs/contributors).

- [@fdarkam](https://github.com/fdarkam) brought the PoE2 port from login and character creation through
  Clearfell gameplay on 0.5.5e and 0.5.5f, including combat, area travel and progression
  ([PR #1](https://github.com/TheEvilLarry/ExileX2/pull/1), waves 3–36).
- [@TheEvilLarry](https://github.com/TheEvilLarry) (Catwarezz) contributed work on movement, skill bar saves, minion gems,
  level generation, combat, items and stash support for Steam build 26744644 in
  [PR #5](https://github.com/TheEvilLarry/ExileX2/pull/5). This branch also incorporates
  their later work (commit 49d4914c4 of their former repository)
  on later acts, endgame, monster behavior, skills and server timing.
- [@overabstractor](https://github.com/overabstractor) mapped the 1.0 login and instance messages, inventory layouts,
  stat IDs and table changes. The 1.0 server and staged data tools adapt
  [their work](https://github.com/overabstractor/LocalExile2/tree/c70a7e49c576598fd641d34f2182122f5e1f7e7f).
- [@osmnbtrclk](https://github.com/osmnbtrclk) contributed the 1.0 reward message, moving attacks, stance and levelgen build fixes in [PR #8](https://github.com/TheEvilLarry/ExileX2/pull/8).

</details>

## Scope and license

ExileX2 is an independent educational project for local testing. It has no affiliation with or endorsement from Grinding Gear Games or [LocalExile](https://github.com/LocalExile/LocalExile). It does not support unauthorized public servers. Source releases exclude the game client, generated game data, accounts, saves and keys.

[License](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md)
