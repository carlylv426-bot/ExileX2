# The client build we work on

**Path of Exile 2 1.0.1, Steam build 27643583.** Frozen on 27 December 2026. Everybody builds, tests and reports against this
build until the maintainers announce a move here. A newer patch is not a reason to change anything on `main`.

| What | Value |
|---|---|
| Steam app | 2694490 |
| Steam build ID | **27643583** |
| Depot 2694491, manifest | `929911663210155425` |
| Depot 2694492, manifest | `5092518418854292152` |
| `PathOfExileSteam.exe`, SHA-256 | `23fcca714ad0198b25062aebfdafbc964e2a10b5fda6cb7c788b83df8cdc6756` |
| `PathOfExile_x64Steam.exe`, SHA-256 | `78bfb7399b59cd3afad9d3701047996be24ab3c9d30c3d6250690a8c893f9902` |
| Server profile | `1.0.1`, the default (`Game_POE2_BUILD` unset) |

## Get this build when Steam has a newer one

Steam always installs the newest patch. This gets the frozen build into a folder of its own, from Steam and with your own account. Your
normal installation stays as it is, so you can go on playing the official game.

1. Press Win+R and open `steam://open/console`. Steam shows a tab named Console.
2. Enter these two lines there, one after the other, each when the one before is finished. Together they load about 155 GB.

   ```text
   download_depot 2694490 2694491 929911663210155425
   download_depot 2694490 2694492 5092518418854292152
   ```

3. The console names the two folders, usually `Steam\steamapps\content\app_2694490\depot_2694491` and `...\depot_2694492`. Copy the
   contents of both into one new folder outside Steam, for example `D:\Games\PoE2-27643583`.
4. [Check the copy](#check-your-copy), then name its `Bundles2` to the setup: `python -B scripts/dev/setup.py data --bundles "D:\Games\PoE2-27643583\Bundles2"`.

**Already have this build? Copy it out of the Steam folder now**, before Steam updates it. Steam may stop offering an old build one day.
**Never pass game files on**, not to other members either: everybody loads them from Steam. If Steam refuses, tell the maintainers its exact message.

## Check your copy

The build ID and the manifests are in `steamapps/appmanifest_2694490.acf` of your Steam library (`buildid`, `InstalledDepots`).
The data generator names the build too:

```powershell
python -B scripts/re/poe2/install_data.py --check
Get-FileHash 'C:\path\to\Path of Exile 2\PathOfExileSteam.exe'
```

Steam replaces the installation when a new patch comes out. Keep a copy of this build in a folder of its own and point
`--bundles` and `Game_POE2_BUNDLES` at its `Bundles2`. Never put client files into Git.

## What this means for a change

- Run the suites on this build only. Results on another build do not count as evidence.
- Name the build in new notes that quote addresses, message IDs or table rows.
- Notes that name an older build, such as 27491293 (1.0), are history. Check them on 27643583 before relying on them.
- The code, the scripts and the tests know this build only. Both servers, the data generator and the test run stop with one message when
  `Game_POE2_BUILD` names another client, or when the game data come from another build.

## Moving to another build

**We stay one league behind the official game.** When a new league starts, the last patch of the league before it is the next build we may
move to. Until the maintainers have moved, this page stays as it is. The manifests of every patch are written down when it comes out, so that its
build can still be loaded later.

Only the maintainers decide it. The move changes this page, `Poe2Build` and `Poe2WireIds` in the server, and `PROFILE`,
`BUILD` and `INDEX` in `install_data.py`, in one pull request. The steps for the data are in [what a game update changed](docs/poe2-update-check.md).
