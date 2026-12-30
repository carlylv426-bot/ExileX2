# Local trial routes on the 1.0.1 Gateway

These encounters are on by default on Steam build 27643583; `Game_POE2_TRIALS=0`
turns them off. Their rooms and many of their numbers are local, not official. Keep the Gateway and
Auth on the same revision. Regenerate the quest objects and later-act monster
varieties with the matching data tools to include the devices and room guards.
The Gateway commits a key hand-in, class choice or point claim using the ordered
`set_trial` character write. The upstream passive tree remains responsible for
class variants, refunds, skill effects and spending points.

## What is not the official game's

The encounters are not checked against the official game. The areas and room
kinds are read from the game's data, but rules of the fights and their numbers are this server's own: among them the guards
and their waves, the pressure zones, the market's prices and what a spring restores. Tests cover how the routes run and
what is saved, not whether the official game does the same. When a recording or the game's data gives a number, replace it.

## Configuration

Enable later acts, quest objects, bosses, ascendancy, passive rules and server
level generation. Leave `Game_POE2_CAMPAIGN_EXITS` unset or set it to `1`.
The four switches below are on; `0` turns the local routes or that layer, and
those after it, off.

| Switch | Effect while on |
| --- | --- |
| `Game_POE2_TRIALS` | Serve the trial areas, lobby gates and reward devices. |
| `Game_POE2_TRIAL_CHALLENGES` | Run the combat challenges and enable higher floors. |
| `Game_POE2_TRIAL_EXPEDITIONS` | Enable rooms, relics, markets, higher tickets and saved Sekhemas checkpoints. |
| `Game_POE2_TRIAL_PATHS` | Offer branching room choices. |

`Game_POE2_TRIAL_NATIVE_SELECTOR=1` (requiring `Game_POE2_OPEN_SCREENS=1`) sends
the verified 1.0.1 Maraketh selector `OpenUi(0x08, 1, 0)` (see [poe2-trial-altar.md](poe2-trial-altar.md)).
The local `/trial` menu remains available. A number can select a class only while
the earned first choice is pending near the altar. `/trial cancel` (or walking away,
matching the client's local-only window close) closes the choice without claiming
points. A subsequent use of the device claims the reward once.

On completing the local Chaos expedition, the Vaal stone chest claims the orb
and any earned second pair of points together. The exit can still claim the
points independently. A full inventory leaves the orb in the treasury, where
`/chaos reward` returns you until it is taken. `/chaos return` returns to the
entrance. Clearing Chaos before Sekhemas never substitutes for the first pair.

## The floor the client builds

A trial floor (`Sanctum_1` to `Sanctum_4`) cannot be the client's own area: its SanctumPlugin throws "SanctumPlugin is
only valid in SanctumAirlock areas" in any area that `SanctumAirlocks` does not list, and that table lists only the
foyers. The Gateway therefore names the floor's first foyer in S->C `0x1e` and gives the plugin the rooms there. The
client builds the foyer and, beside it, each room of the list; the generator does the same (`SanctumEntry`,
`Poe2TrialTerrain`). For everything else (tickets, exits, saves, rules) the area stays the floor.

One level holds the seven rooms of the local sequence and the guardian's. The player is moved from one to the next, as
before. Each of the seven leads into a treasure room, as its way out would otherwise be closed at the level's side (a
gauntlet's goal lies in that way). The treasure rooms are empty: the server creates none of their objects.

Seen in the client (1.0.1, 29 December 2026): it takes the eight entries, and its tile hash is the generator's on seeds 1
and 2 of the first floor and on seed 2 of the other three. The first floor was walked through twice, by all seven rooms,
the guardian, the altar and the way out. After an entry, a `WARNING ... the client's level differs` line in the Gateway's
log says that a level is not the same. The bytes are described in [the level generation notes](re/011-level-generation.md).

## Save boundaries

* In G2_13, use `/trial resume` or the altar after a disconnect or a server
  restart. The optional character checkpoint stores the route, cleared rooms,
  honour, relic totals, effects, water, keys, market and outstanding rewards.
  The current fight or objective restarts. Confirm a new rematch again if the
  Gateway restarted before it spent your pass. Chaos room progress stays
  session-only. Committed flags, items, points and class persist.
* These flags are in the client's table of an instance's flags, but stay with
  the character (`Poe2InstanceFlags.TrialProgress`): the cleared first floor
  (`Sanctum-KillFloorBossCompleted`), the way from the temple to the twins and
  Ashar (`Sanctum-KillBossEntered`, `Sanctum-KillBossCompleted`), the cleared
  Trial of Chaos (`UtlimatumTrialComplete`) and its unopened chest
  (`UltimatumRewardsClaimable`). A save that lost one of the two clears while
  every area change took them gets it back on the next entry: the key's "used"
  flag is there and the clear's points are not. A lost chest or a lost run to
  Ashar cannot be told from the save and does not come back.
* A save from before this feature has no checkpoint. The server rejects an
  invalid checkpoint or one without the matching character and ticket state.
  `/trial abandon` ends the current attempt and removes its checkpoint.
* `/trial recover` in the appropriate lobby repairs a held flag from the
  carried quest item. This works with the base trial switch, even without
  challenges or expeditions. It cannot create a missing ticket or award points.
* If a legacy character retained the class confirmation flag but lost the
  class before claiming its first points, revisit the first altar. Recovery
  requires the floor clear and consumed key, with no conflicting held flag
  or allocated ascendancy nodes. Choose the class explicitly, then use the
  altar again for the normal claim.

## With trials off

The ordinary quest rules still count both unspent quest keys in the backpack
or on the cursor when a character rejoins. An old trial flag does not block
the `/ascendancy` test command or change how the native choice works. The Gateway
omits the eight trial devices and hazards even with a newly generated quest
catalogue. With trials on, the server reserves the keys for lobby recovery
and the first class choice for a cleared floor across all campaign areas.

## Verification

The trial tests cover admission and failed attempts, competing or repeated
claims, saved choices, reconnects, temporary effects, and JSON and SQLite
write failures. The staged tests also require the matching server tables and
client data. Room planning and difficulty include local approximations.
Client presentation, native cancellation and complete live playthroughs
require separate in-game checks.

An object the server sends closes the ground under its model, so a room's goal can
lie on closed ground: the Gateway moves it to the nearest cell reached from the
room's entry. A floor that still cannot be played ends at its first room, and the
Gateway's log says `trial: <floor> REFUSED` with the room and the cell. The altar's
model leaves no open ground within 11 cells of it, so its use is taken from where a
click's own walk ends. What nobody has seen in the client yet is [QUEST-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-36).
