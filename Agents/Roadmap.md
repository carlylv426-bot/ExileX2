# ExileX2 · PoE2 feature roadmap

[Open the tracker](https://exilex2-tracker.exile2.workers.dev) · [Pick up a task with an AI](roadmap/START.md) · [What works today](Status.md) · [Build and test](GettingStarted.md)

The goal is a reproducible local PoE2 1.0.1 session on the [frozen client build](ClientBuild.md). A character should be able to finish an encounter, claim the reward, move to another zone and come back with the right inventory, build and progress. The milestones below define what contributors can demonstrate at each step.

## Milestones

| Stage | What to demonstrate | Start here |
|---|---|---|
| 1 · Reliable sessions | Check the installed build, select the right character and retain gold, gear and cursor items across reconnects, failed writes and full bags. | [Build check](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-03) · [Save order](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-02) · [Full bag](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-01) |
| 2 · First playable route | Start before the Miller encounter, earn Renly’s reward once, reach the Grelwood on several seeds and return through the right instance. Repeat in a local session. | [Start area](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-01) · [Generation](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-01) · [Live route](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-02) |
| 3 · Combat and character builds | Compare hit timing, converted damage and Spirit before and after equipment changes. Test weapon-set passives and confirm that Echo’s Reflection uses the copied attack. | [Reflection](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-01) · [Damage](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-01) · [Weapon sets](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-01) |
| 4 · Campaign progression | Verify distinct boss credit, quest hand-ins, checkpoints, zone transitions and access to later acts. Recheck the endgame unlock after rejoining. | [Red Vale](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-01) · [Caravan](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-06) · [Hub unlock](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-10) |
| 5 · Economy and endgame | Preserve value through crafting, partial stacks, vendor trades and stash moves. Run a waystone and verify objective credit, portals and Atlas recovery. | [Salvage](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-02) · [Sale quote](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-03) · [Atlas](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md) |
| 6 · Release evidence | Publish build-specific results for simulated and live sessions. Include known gaps and explicitly mark anything untested. | [Compatibility matrix](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-06) |

## Using the list

Areas can proceed in parallel. Each task’s `needs` field lists the actual prerequisites. **P0** covers data loss, build compatibility and first-route blockers. **P1** fills gameplay and reliability gaps. **P2** extends coverage and optional features.

**Implementation** tasks describe a specific change. **Regression** tasks ask for a repeatable check and a fix if it reproduces a problem. **Investigation** tasks require evidence before changing behavior. **Live check** tasks require an authorized local playtest. A passing server simulation alone cannot complete a live check.

Select an ID for the evidence, work, acceptance criteria, files and focused test. The [task list on main](roadmap/tasks.json) records completion and proof. The tracker reads open claims and pull requests directly from GitHub. A closed issue alone does not mark a task complete. Historical archive-dependent test counts have no bearing on these milestones.

## Task index

### [Saves & recovery](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [SAVE-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-01) | P0 | Live check | Recover a held stack across a full-backpack reconnect | — |
| [SAVE-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-02) | P0 | Regression | Order inventory writes through error and transfer paths | — |
| [SAVE-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-03) | P0 | Implementation | Keep purchased items and gold in one durable transaction | SAVE-02 |
| [SAVE-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-04) | P0 | Implementation | Preserve saved uniques when the catalogue is incomplete | — |
| [SAVE-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-05) | P0 | Implementation | Keep nested jewels recoverable across missing item data | SAVE-04 |
| [SAVE-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-06) | P1 | Regression | Restore unsold items when both cursor and bag are occupied | — |
| [SAVE-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-07) | P1 | Regression | Keep the active weapon set synchronized on rejoin | — |
| [SAVE-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-08) | P1 | Investigation | Isolate shared stash updates across overlapping local sessions | SAVE-02 |
| [SAVE-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-09) | P0 | Regression | Order cursor and stash writes on the normal path | — |
| [SAVE-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-10) | P0 | Regression | Keep an earlier session from undoing a vendor payment | SAVE-03, SAVE-08 |
| [SAVE-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-11) | P0 | Regression | Protect quest, waypoint and build saves across overlapping sessions | SAVE-08, SAVE-10 |
| [SAVE-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-12) | P1 | Regression | Keep the latest weapon set across overlapping sessions | SAVE-07, SAVE-10 |
| [SAVE-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-13) | P1 | Regression | Recover the backup sequence after an interrupted replacement | — |
| [SAVE-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-14) | P1 | Regression | Refresh a previously held backup on the next write | SAVE-13 |
| [SAVE-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-15) | P1 | Regression | Read across two consecutive atomic save replacements | — |
| [SAVE-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-16) | P1 | Investigation | Distinguish empty, null and missing account stores | — |
| [SAVE-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-17) | P1 | Investigation | Inspect account state after a failed file replacement | — |
| [SAVE-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-18) | P1 | Regression | Resume a partially populated account import by record ID | — |
| [SAVE-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-19) | P1 | Regression | Keep a completed import final if archival rename fails | SAVE-18 |
| [SAVE-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-20) | P1 | Regression | Roll back a conflicting record late in account import | SAVE-18 |
| [SAVE-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-21) | P1 | Regression | Restore both character records after a cancelled deletion | — |
| [SAVE-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-22) | P1 | Regression | Ignore a late update after character name reuse | SAVE-21 |
| [SAVE-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-23) | P1 | Regression | Keep identically numbered stash tabs separate by account | — |
| [SAVE-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-24) | P1 | Regression | Undo a stash header and several tab updates together | SAVE-23 |
| [SAVE-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-25) | P1 | Regression | Reverse nested in-memory changes on outer rollback | — |
| [SAVE-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-26) | P1 | Regression | Continue restoring memory when an undo callback throws | SAVE-25 |
| [SAVE-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-27) | P1 | Regression | Check visibility of an uncommitted save from a second reader | — |
| [SAVE-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-28) | P1 | Regression | Drain remaining sessions after one handler faults | — |
| [SAVE-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-29) | P1 | Regression | Retry shutdown after a timed-out save completes | — |
| [SAVE-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-30) | P1 | Regression | Count only pending handlers in a shutdown timeout | SAVE-28 |
| [SAVE-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-31) | P1 | Regression | Keep a failed save isolated from another character’s queue | SAVE-02 |
| [SAVE-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-32) | P1 | Regression | Freeze queued inventory snapshots before the caller edits its lists | SAVE-09 |
| [SAVE-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-33) | P1 | Regression | Play a Hardcore death from the last hit to the character list | — |
| [SAVE-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-34) | P2 | Implementation | Keep the import source available until the outer transaction commits | — |
| [SAVE-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-35) | P1 | Implementation | Check character ownership before retiring an account file | — |
| [SAVE-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-36) | P1 | Investigation | Distinguish conflicting copies of one ID within a legacy import | — |
| [SAVE-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-37) | P1 | Implementation | Separate an inaccessible import path from an absent file | — |
| [SAVE-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-38) | P1 | Regression | Restore gem identity through the JSON to SQLite migration | — |
| [SAVE-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-39) | P1 | Regression | Undo a partially completed gem conversion on a table error | — |
| [SAVE-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-40) | P1 | Implementation | Reject the whole inventory transfer when either saved row is missing | — |
| [SAVE-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-41) | P1 | Regression | Roll back the old and displaced saves when a rename aborts | — |
| [SAVE-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-42) | P1 | Implementation | Stop a stale rename from moving a replacement character’s save | — |
| [SAVE-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-43) | P1 | Investigation | Compare character selection order for simultaneous creations | — |
| [SAVE-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-44) | P1 | Regression | Retry a transient replacement with the same flushed file | — |
| [SAVE-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-45) | P1 | Regression | Keep the database readable after one broken character record | — |
| [SAVE-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-46) | P1 | Investigation | Follow unknown item fields through a real inventory move | — |
| [SAVE-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-47) | P2 | Regression | Bound the warning when two save schemas have many differences | — |
| [SAVE-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-48) | P1 | Regression | Recover when Auth goes away between the probe and the schema reply | — |
| [SAVE-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-49) | P1 | Regression | Cancel one waiting save without consuming a session sequence number | — |
| [SAVE-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-50) | P1 | Regression | Keep a write queued by a synchronous save callback in the drain | — |
| [SAVE-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-51) | P1 | Investigation | Trace a reporting callback that throws while saves are pending | — |
| [SAVE-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-52) | P1 | Regression | Resume an outer trial save after catching a nested mutation error | — |
| [SAVE-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-53) | P1 | Investigation | Check ownership of a pending attachment rejected inside a trial | — |
| [SAVE-54](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-54) | P1 | Implementation | Guard shared stash settings when another character takes over | — |
| [SAVE-55](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-55) | P1 | Investigation | Check whether a refused trial snapshot advances the write order | — |
| [SAVE-56](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-56) | P1 | Regression | Protect a single points balance across three account operations | — |
| [SAVE-57](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-57) | P1 | Investigation | Distinguish a delayed checkpoint from a later partial trial write | — |
| [SAVE-58](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SAVE.md#save-58) | P1 | Investigation | Account for a fault in a shutdown cancellation callback | — |

### [Items & crafting](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [ITEM-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-01) | P0 | Regression | Preserve a ground stack when the backpack is full | — |
| [ITEM-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-02) | P0 | Implementation | Pay the entire salvage reward or keep the gear | — |
| [ITEM-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-03) | P1 | Investigation | Carry item level through a successful Orb of Chance | — |
| [ITEM-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-04) | P1 | Implementation | Connect source restrictions to the unique drop pool | — |
| [ITEM-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-05) | P1 | Live check | Validate quality gains by rarity and gear type | — |
| [ITEM-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-06) | P1 | Regression | Distinguish unique augment permissions from socket effects | — |
| [ITEM-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-07) | P2 | Investigation | Classify special essence effects before applying them | — |
| [ITEM-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-08) | P2 | Live check | See the Hinekora’s Lock preview in the real client | — |
| [ITEM-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-09) | P2 | Live check | Verify active omen feedback in the inventory | — |
| [ITEM-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-10) | P0 | Regression | Keep a rolled jewel intact across a sword save | — |
| [ITEM-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-11) | P1 | Regression | Redirect a pending chest opening to a second chest | — |
| [ITEM-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-12) | P1 | Regression | Fill the backpack while walking to a drop | ITEM-01 |
| [ITEM-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-13) | P1 | Regression | Round-trip a split stack through the ground | — |
| [ITEM-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-14) | P2 | Investigation | Isolate seeded drop rolls from unrelated encounters | — |
| [ITEM-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-15) | P1 | Investigation | Check Chaos when the replacement pool is empty | — |
| [ITEM-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-16) | P1 | Regression | Charge currency only for an accepted craft | ITEM-15 |
| [ITEM-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-17) | P1 | Investigation | Trace an annulment omen with one removable modifier | — |
| [ITEM-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-18) | P1 | Regression | Keep rolled implicits stable through explicit rerolls | — |
| [ITEM-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-19) | P1 | Regression | Restore overflow only into an adequate free footprint | — |
| [ITEM-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-20) | P1 | Regression | Retry a socket move after the equipped sword changes | ITEM-10 |
| [ITEM-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-21) | P1 | Regression | Swap differently sized armour with a crowded backpack | — |
| [ITEM-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-22) | P1 | Investigation | Keep fractional salvage payouts consistent on refusal | ITEM-02 |
| [ITEM-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-23) | P1 | Regression | Respect an explicit zero weight before a matching default | — |
| [ITEM-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-24) | P1 | Regression | Select a modifier across a total larger than a signed 32-bit count | — |
| [ITEM-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-25) | P1 | Regression | Release a blocked modifier family after its blocking affix is removed | — |
| [ITEM-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-26) | P2 | Investigation | Rank tied modifier tiers with an ineligible higher tier | — |
| [ITEM-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-27) | P1 | Regression | Avoid half a rare name when one word list has no matching entry | — |
| [ITEM-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-28) | P1 | Regression | Apply an implicit affix-limit change during a rarity upgrade | — |
| [ITEM-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-29) | P1 | Investigation | Intersect kind and family restrictions on a Regal upgrade | — |
| [ITEM-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-30) | P1 | Regression | Rebuild the Exalted candidate pool between two additions | ITEM-25 |
| [ITEM-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-31) | P1 | Regression | Retain a fracture when scouring removes the remaining modifiers | — |
| [ITEM-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-32) | P1 | Regression | Skip a fractured roll inside a multi-stat Divine reroll | ITEM-31 |
| [ITEM-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-33) | P1 | Investigation | Trace a Divine Orb redirected to implicit values | — |
| [ITEM-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-34) | P1 | Regression | Round-trip the base defence roll of hybrid armour | — |
| [ITEM-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-35) | P1 | Investigation | Trace which corruption outcomes the corruption omen excludes | — |
| [ITEM-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-36) | P1 | Regression | Preserve a corruption enchantment beside native implicits | — |
| [ITEM-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-37) | P1 | Regression | Refuse a mirror copy when the freed currency cell is too small | — |
| [ITEM-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-38) | P1 | Regression | Keep mirrored socket contents independent of later changes to the original | ITEM-37 |
| [ITEM-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-39) | P1 | Regression | Add the final augment socket without displacing occupied sockets | — |
| [ITEM-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-40) | P1 | Investigation | Trace Jeweller’s Orb progression on a gem with existing supports | — |
| [ITEM-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-41) | P1 | Investigation | Refresh equipped bonuses when an item is identified in place | — |
| [ITEM-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-42) | P1 | Regression | Advance gamepad currency selection after the first stack empties | — |
| [ITEM-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-43) | P1 | Investigation | Choose chest kinds by area | — |
| [ITEM-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-44) | P1 | Regression | Distribute a three-to-one debit across uneven occupied slots | — |
| [ITEM-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-45) | P1 | Investigation | Determine whether a blocked output advances a random recipe | — |
| [ITEM-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-46) | P1 | Regression | Resolve a waystone recipe with mixed rarities independently of slot order | — |
| [ITEM-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-47) | P0 | Regression | Protect nested items against destructive bench recipes | — |
| [ITEM-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-48) | P1 | Implementation | Reject negative gold costs in the gem reshaping table | — |
| [ITEM-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-49) | P1 | Regression | Consume instilling ingredients by cell after a manual replacement | — |
| [ITEM-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-50) | P1 | Implementation | Refuse instilling recipes with no writable enchantment slot | — |
| [ITEM-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-51) | P1 | Regression | Recalculate a granted notable across weapon-specific passive sets | — |
| [ITEM-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-52) | P1 | Investigation | Trace the Sinister socket granted through Zarokh's Gift | — |
| [ITEM-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-53) | P1 | Regression | Keep the reveal omen and seed when the Well has no legal options | — |
| [ITEM-54](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-54) | P1 | Regression | Resume a granted Well reroll without spending another omen | — |
| [ITEM-55](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-55) | P1 | Implementation | Apply the listed-item guard to Forgemarks | — |
| [ITEM-56](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-56) | P1 | Implementation | Refuse an upgrading mark that lost its original modifier index | — |
| [ITEM-57](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-57) | P1 | Regression | Abort a multi-mark reforge when the last family is blocked | — |
| [ITEM-58](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-58) | P1 | Implementation | Aggregate repeated anvil ingredients before consuming metal | — |
| [ITEM-59](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-59) | P1 | Investigation | Reconcile an anvil result with a changed equipment footprint | — |
| [ITEM-60](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-60) | P1 | Implementation | Count existing stack room and the vacated cell in salvage planning | — |
| [ITEM-61](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-61) | P1 | Regression | Advance two worn siphoners on the same qualifying kill | — |
| [ITEM-62](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-62) | P1 | Regression | Restart an in-progress siphon on a replacement application | — |
| [ITEM-63](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-63) | P1 | Regression | Upgrade only eligible skills on a mixed Perfect Flux target | — |
| [ITEM-64](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-64) | P1 | Regression | Resume a partially defeated pack without respawning individual guards | — |
| [ITEM-65](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-65) | P1 | Regression | Keep two active strongbox encounters independent | — |
| [ITEM-66](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-66) | P1 | Regression | Preserve an active Secret Compartments omen when using a key | — |
| [ITEM-67](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-67) | P1 | Investigation | Trace an interrupted save between a strongbox payment and its state | — |
| [ITEM-68](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-68) | P1 | Regression | Pause a timed strongbox while the player is beyond its reach | — |
| [ITEM-69](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-69) | P1 | Regression | Filter incomplete guard packs without losing valid additional groups | — |
| [ITEM-70](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-70) | P1 | Investigation | Check guard placement when the preferred strongbox ring is occluded | — |
| [ITEM-71](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-71) | P1 | Regression | Remove a strongbox pack modifier before the first wave | — |
| [ITEM-72](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-72) | P1 | Regression | Combine a restricted strongbox drop with its extra runes | — |
| [ITEM-73](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-73) | P2 | Implementation | Retain uncredited gold when a pickup reaches the wallet ceiling | — |
| [ITEM-74](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-74) | P1 | Investigation | Check pickup eligibility before a staggered drop is announced | — |
| [ITEM-75](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-75) | P1 | Regression | Restart item visibility dwell time after a brief approach | — |
| [ITEM-76](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-76) | P1 | Regression | Release a distant item's visibility pin when the walk is cancelled | — |
| [ITEM-77](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-77) | P1 | Regression | Use the kill-time loot modifiers for a delayed boss payout | — |
| [ITEM-78](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-78) | P1 | Regression | Carry reward ownership through a full-bag redrop and return | — |
| [ITEM-79](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-79) | P1 | Investigation | Reconcile a stored one-time reward with a flag earned elsewhere | — |
| [ITEM-80](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-80) | P1 | Regression | Keep the secondary offering drop independent of primary pickup credit | — |
| [ITEM-81](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-81) | P1 | Investigation | Compare direct re-entry with pruning at the ground-item lifetime | — |
| [ITEM-82](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-82) | P1 | Investigation | Resolve a third area entry during a pending ground-item handoff | — |
| [ITEM-83](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ITEM.md#item-83) | P1 | Implementation | Keep acknowledged ground items when another visit's save task faults | — |

### [World & travel](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [WORLD-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-01) | P0 | Regression | Exercise a second zone across multiple seeds | — |
| [WORLD-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-02) | P0 | Live check | Verify Clearfell travel in a live 1.0 session | — |
| [WORLD-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-03) | P0 | Regression | Keep town portals tied to the originating instance | — |
| [WORLD-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-04) | P1 | Implementation | Distinguish boss checkpoints on the area map | — |
| [WORLD-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-05) | P1 | Live check | Check both directions of the Ogham Manor stairs | — |
| [WORLD-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-06) | P1 | Implementation | Align the Act 2 caravan ramps with collision | — |
| [WORLD-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-07) | P1 | Investigation | Define Act 4 island access and return rules | — |
| [WORLD-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-08) | P1 | Investigation | Recheck later-act generation failures on 1.0 | — |
| [WORLD-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-09) | P1 | Implementation | Recover a waystone run with no reachable objective | — |
| [WORLD-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-10) | P2 | Investigation | Connect a native Atlas selection to the server layout | — |
| [WORLD-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-11) | P0 | Regression | Complete the seed-1 Clearfell round trip in simulation | — |
| [WORLD-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-12) | P1 | Implementation | Ride the Ogham Manor lift to Count Geonor's arena | — |
| [WORLD-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-13) | P1 | Investigation | Resolve saved checkpoint order after one marker disappears | — |
| [WORLD-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-14) | P1 | Regression | Distinguish waypoint zero from the first lit checkpoint | — |
| [WORLD-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-15) | P1 | Regression | Restore independent revive points in two areas | WORLD-13 |
| [WORLD-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-16) | P1 | Regression | Start another lift ride after checkpoint interruption | WORLD-12 |
| [WORLD-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-17) | P1 | Investigation | Resolve two exits reached during one movement update | — |
| [WORLD-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-18) | P1 | Investigation | Separate return gate arming from a blocked move | — |
| [WORLD-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-19) | P1 | Regression | Use the last portal scroll through competing inputs | WORLD-03 |
| [WORLD-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-20) | P1 | Investigation | Trace death between portal payment and cast contact | WORLD-19 |
| [WORLD-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-21) | P1 | Regression | Repeat a caravan stop selection during departure | WORLD-06 |
| [WORLD-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-22) | P1 | Investigation | Compare blocked waypoint landings with different approach directions | — |
| [WORLD-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-23) | P1 | Regression | Exclude hideouts with valid campaign topologies | — |
| [WORLD-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-24) | P1 | Regression | Clamp later-area levels without changing area identity | — |
| [WORLD-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-25) | P1 | Investigation | Trace a caravan stop with a missing area reference | — |
| [WORLD-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-26) | P1 | Regression | Distinguish identical staircase filenames in separate room sets | WORLD-05 |
| [WORLD-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-27) | P1 | Investigation | Resolve a room with disagreeing entrance destinations | — |
| [WORLD-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-28) | P1 | Investigation | Check partial entrance descriptions against fallback room names | — |
| [WORLD-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-29) | P1 | Regression | Preserve repeated point names across room sections | — |
| [WORLD-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-30) | P1 | Regression | Isolate an ambiguous telepad from a valid pair | WORLD-29 |
| [WORLD-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-31) | P1 | Regression | Keep lift destination labels independent across directions | WORLD-12 |
| [WORLD-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-32) | P1 | Regression | Resolve transition labels inherited by sibling object types | — |
| [WORLD-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-33) | P1 | Regression | Check league filtering through an intermediate object type | — |
| [WORLD-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-34) | P1 | Investigation | Distinguish moved duplicates from reordered placements | — |
| [WORLD-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-35) | P1 | Regression | Select the NPC from a tile containing multiple model records | — |
| [WORLD-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-36) | P2 | Investigation | Check compass codes at axis and diagonal boundaries | — |
| [WORLD-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-37) | P2 | Investigation | Trace direction selection with one free compass slot | — |
| [WORLD-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-38) | P1 | Regression | Keep strict world map matching separate from wildcard fallback | — |
| [WORLD-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-39) | P1 | Regression | Check feature draw counts at chance and placement boundaries | — |
| [WORLD-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-40) | P2 | Investigation | Trace extra feature chance after a capped repeat sequence | WORLD-39 |
| [WORLD-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-41) | P2 | Implementation | Bring monsters out of the tomb walls | — |
| [WORLD-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-42) | P2 | Implementation | Place the exploding pigs of Ogham Village | — |
| [WORLD-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-43) | P2 | Implementation | Release the small scarabs from their spawners | — |
| [WORLD-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-44) | P2 | Investigation | Tell the four prison spawners apart | — |
| [WORLD-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-45) | P1 | Implementation | Open the secret door in the mausoleum | — |
| [WORLD-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-46) | P2 | Implementation | Trigger the totem walls below the Eye of Hinekora | — |
| [WORLD-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-47) | P1 | Implementation | Make the waypoint on Makoru’s ship clickable from the pier | — |
| [WORLD-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-48) | P1 | Implementation | Return to the ship from an island’s shore | — |
| [WORLD-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-49) | P2 | Implementation | Put quest objects of tiles at their own height | — |
| [WORLD-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-50) | P1 | Investigation | Find why some seeds of the Grelwood stop | — |
| [WORLD-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-51) | P1 | Live check | Compare Act 1 layouts with the client beyond three seeds | — |
| [WORLD-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-52) | P1 | Live check | See monsters come and go with the player's distance in the real client | — |
| [WORLD-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-53) | P1 | Regression | Expire a shared field only after the last visitor leaves | — |
| [WORLD-54](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-54) | P1 | Regression | Keep a guest’s chosen instance after the creator opens another | — |
| [WORLD-55](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-55) | P1 | Regression | Carry the host’s quest snapshot into a guest’s area response | — |
| [WORLD-56](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-56) | P1 | Regression | Take a consistent instance list while players change areas | — |
| [WORLD-57](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-57) | P1 | Regression | Leave an abandoned transfer at the original instance | — |
| [WORLD-58](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-58) | P1 | Regression | Ignore an old connection closing after the same field was reassigned | — |
| [WORLD-59](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-59) | P1 | Investigation | Trace a reconnect with an older town ticket after a field transfer | — |
| [WORLD-60](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-60) | P1 | Regression | Keep the replacement login link when the first login is forgotten | — |
| [WORLD-61](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-61) | P1 | Regression | Decode signed cell heights across palette boundaries | — |
| [WORLD-62](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-62) | P1 | Regression | Align turned sub-tile height samples with their walking cells | — |
| [WORLD-63](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-63) | P1 | Regression | Reuse one hull in different orientations without sharing a plane selection | — |
| [WORLD-64](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-64) | P1 | Regression | Keep projectile passage when all four walking corners close | — |
| [WORLD-65](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-65) | P1 | Regression | Combine crossing falloffs at an empty tile corner | — |
| [WORLD-66](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-66) | P1 | Regression | Stamp a rotated hull extension into its neighbouring tile | — |
| [WORLD-67](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-67) | P1 | Implementation | Reject incomplete hull planes before stamping any cells | — |
| [WORLD-68](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-68) | P1 | Regression | Resolve layer and walk flags from different ancestors | — |
| [WORLD-69](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-69) | P1 | Implementation | Stop cyclic base tiles before recursive field lookup | — |
| [WORLD-70](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-70) | P1 | Implementation | Reject a recursive tile list without losing repeated includes | — |
| [WORLD-71](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-71) | P1 | Regression | Intersect tile restrictions before indexing replacement candidates | — |
| [WORLD-72](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-72) | P1 | Investigation | Trace a transition found only in the first mesh of a tile | — |
| [WORLD-73](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-73) | P1 | Regression | Drop a spawner mirror only on a tile with unconstrained edges | — |
| [WORLD-74](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-74) | P1 | Regression | Match nested sub-tile poses between object and doodad placement | — |
| [WORLD-75](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-75) | P2 | Regression | Choose a reskin separately for each active mesh | — |
| [WORLD-76](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-76) | P1 | Regression | Carry the room header’s monster exclusion into cell space | — |
| [WORLD-77](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-77) | P1 | Regression | Read the overlap field across the room header layout change | — |
| [WORLD-78](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-78) | P1 | Regression | Remove a turned tile from a covered cell and use the vacated area | — |
| [WORLD-79](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-79) | P1 | Regression | Normalise tile heights inside an offset graph view | — |
| [WORLD-80](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-80) | P2 | Regression | Respect locked ground vertices when ordinary checks are disabled | — |
| [WORLD-81](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-81) | P1 | Investigation | Compare the last listed checkpoint with the full byte accepted for travel | — |
| [WORLD-82](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-82) | P1 | Regression | Keep the nearest checkpoint current where two approach zones meet | — |
| [WORLD-83](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-83) | P1 | Regression | Refill once when a map boss checkpoint overlaps an ordinary one | — |
| [WORLD-84](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-84) | P1 | Investigation | Trace the revive target after a checkpoint trip with no landing | — |
| [WORLD-85](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-85) | P1 | Regression | Land beside a checkpoint when another standing body occupies the preferred cell | — |
| [WORLD-86](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-86) | P1 | Investigation | Order late lighting callbacks from two visits in the same login | — |
| [WORLD-87](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-87) | P1 | Investigation | Revisit the ship panel’s opening cell after walking away | — |
| [WORLD-88](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-88) | P1 | Investigation | Compare an unlocked waypoint with the gate on the same town pin | — |
| [WORLD-89](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-89) | P1 | Regression | Exclude shared branches and later towns from proof of passing a gate | — |
| [WORLD-90](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-90) | P1 | Regression | Link a newly visible ship ghost to an object that already exists | — |
| [WORLD-91](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-91) | P1 | Investigation | Locate the parked caravan exit when only the side copy was decoded | — |
| [WORLD-92](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-92) | P1 | Investigation | Pause across the scheduled departure of Alva’s lift | — |
| [WORLD-93](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-93) | P1 | Investigation | Restore shared cells when a secret door overlaps an arena field | — |
| [WORLD-94](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-94) | P1 | Investigation | Compare two copies of a secret switch before and after re-entry | — |
| [WORLD-95](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-95) | P1 | Investigation | Open one exit gated by both a quest flag and a local action | — |
| [WORLD-96](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-96) | P1 | Investigation | Reconcile campaign and endgame catalogues that share a travel key | — |
| [WORLD-97](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-97) | P1 | Investigation | Carry the source pose through an explicit telepad route | — |
| [WORLD-98](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-98) | P1 | Investigation | Resolve complementary height and pose records for one captured object | — |
| [WORLD-99](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-99) | P1 | Implementation | Validate a town exit’s own entrance number before writing the index | — |
| [WORLD-100](https://github.com/TheEvilLarry/ExileX2/blob/tracker/WORLD.md#world-100) | P1 | Investigation | Distinguish a local landing from a separate outbound door on the same tile | — |

### [Campaign & quests](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [QUEST-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-01) | P0 | Implementation | Start fresh characters before the Miller fight | — |
| [QUEST-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-02) | P0 | Regression | Retry Renly’s reward with a full backpack | — |
| [QUEST-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-03) | P0 | Regression | Carry the Red Vale artifacts to the Tree of Souls | — |
| [QUEST-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-04) | P0 | Live check | Verify the Fallen Hooded One on the 1.0 client | — |
| [QUEST-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-05) | P1 | Implementation | Open the Grim Tangle roots at the quest cue | — |
| [QUEST-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-06) | P1 | Regression | Trace the Act 1 finale into the Vastiri Outskirts | — |
| [QUEST-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-07) | P1 | Implementation | Implement the missing Water Goddess quest interaction | — |
| [QUEST-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-08) | P1 | Investigation | Trace the Halani Gates switches and progression | — |
| [QUEST-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-09) | P1 | Regression | Validate the Act 3 quest handoff after Doryani | — |
| [QUEST-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-10) | P1 | Investigation | Verify campaign completion unlocks the Ziggurat Refuge | — |
| [QUEST-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-11) | P0 | Regression | Save the quest reward and its claim flag together | QUEST-02, SAVE-10, SAVE-11 |
| [QUEST-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-12) | P1 | Regression | Redirect a pending conversation to another NPC | — |
| [QUEST-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-13) | P1 | Investigation | Trace interrupted dialogue across a return to town | — |
| [QUEST-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-14) | P1 | Regression | Reject a late continuation after the speaker changes state | QUEST-13 |
| [QUEST-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-15) | P1 | Investigation | Isolate dialogue variants sharing one NPC identity | — |
| [QUEST-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-16) | P1 | Regression | Read two story glyphs from neighbouring tiles | — |
| [QUEST-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-17) | P1 | Investigation | Retire a pending Hooded One bark on release | — |
| [QUEST-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-18) | P1 | Regression | Resolve a queued gate interaction after Renly moves | — |
| [QUEST-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-19) | P1 | Investigation | Track the lute after opening the box without picking it up | — |
| [QUEST-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-20) | P1 | Regression | Deliver the lute after moving it between inventory cells | QUEST-19 |
| [QUEST-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-21) | P1 | Regression | Use a passive book while the tree is open | — |
| [QUEST-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-22) | P1 | Regression | Invalidate a closed reward choice across different speakers | — |
| [QUEST-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-23) | P1 | Regression | Approach the memorial gate with keys acquired in either order | — |
| [QUEST-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-24) | P1 | Regression | Rebuild the arena gate after Lachlann’s death | — |
| [QUEST-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-25) | P1 | Investigation | Rejoin while Leitis is leaving the execution site | — |
| [QUEST-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-26) | P1 | Investigation | Restore Tree of Souls dialogue after a partial conversation | — |
| [QUEST-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-27) | P1 | Regression | Repeat Una’s song request while the roots are opening | QUEST-05 |
| [QUEST-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-28) | P1 | Regression | Retry the Flame Ruby hand-in after a disabled visit | — |
| [QUEST-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-29) | P1 | Regression | Separate meeting Oswald from handing over the hammer | — |
| [QUEST-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-30) | P1 | Investigation | Reconstruct implied quest flags from sparse hand-in saves | — |
| [QUEST-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-31) | P1 | Regression | Separate caravan boarding from visiting a gated stop | — |
| [QUEST-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-32) | P1 | Investigation | List the hazards in the Trial of Chaos rooms | — |
| [QUEST-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-33) | P1 | Implementation | Take an Inscribed Ultimatum at the trial’s entrance | — |
| [QUEST-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-34) | P1 | Investigation | Name the choices the Trialmaster offers | QUEST-32 |
| [QUEST-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-35) | P2 | Investigation | Write the right boss into a ten-room trial key | — |
| [QUEST-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-36) | P1 | Live check | Play the Trial of the Sekhemas and the Trial of Chaos through in the client | — |
| [QUEST-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-37) | P1 | Regression | Separate table-bound session flags from persistent PoEM progress | — |
| [QUEST-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-38) | P1 | Investigation | Trace a late instance flag update across the retention limit | — |
| [QUEST-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-39) | P1 | Regression | Keep a room-specific entrance marker out of unrelated rooms | — |
| [QUEST-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-40) | P1 | Investigation | Check whether duplicate generator placements can power both steps | — |
| [QUEST-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-41) | P1 | Regression | Re-evaluate a nearby dependent marker after its prerequisite fires | — |
| [QUEST-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-42) | P1 | Investigation | Resume the digsite after leaving during the forging delay | — |
| [QUEST-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-43) | P1 | Investigation | Choose a nearby unfinished conversation when another speaker is out of reach | — |
| [QUEST-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-44) | P1 | Regression | Publish a script’s waypoint grants as a single usable set | — |
| [QUEST-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-45) | P1 | Regression | Choose a relic carrier after filtering monsters with suppressed drops | — |
| [QUEST-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-46) | P1 | Regression | Carry distinct relics without duplicating repeated drop markers | — |
| [QUEST-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-47) | P2 | Regression | Preserve a fully populated quest flag set in a component update | — |
| [QUEST-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-48) | P1 | Regression | Finish raising treasure when the final blast wakes no monsters | — |
| [QUEST-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-49) | P1 | Regression | Unearth one expedition target caught by consecutive blasts | — |
| [QUEST-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-50) | P1 | Investigation | Follow the primed quest step after taking back a full chain | — |
| [QUEST-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-51) | P1 | Investigation | Check the path to an unearthed pack beside a thin wall | — |
| [QUEST-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-52) | P1 | Regression | Serialize two ready ritual altars through delayed ring cleanup | — |
| [QUEST-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-53) | P1 | Regression | Credit a fallen guard to only one of two nearby altars | — |

### [Skills & supports](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [SKILL-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-01) | P0 | Implementation | Time Reflection hits from the copied attack | — |
| [SKILL-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-02) | P1 | Investigation | Check Reflection’s Cyclone channel lifecycle | — |
| [SKILL-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-03) | P1 | Live check | Verify Echo support sockets in a local session | — |
| [SKILL-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-04) | P1 | Implementation | Reject gem upgrades with missing level data | — |
| [SKILL-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-05) | P1 | Investigation | Trace gem requirements through gear changes | — |
| [SKILL-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-06) | P1 | Investigation | Inventory PoE2 skill dispatch coverage | — |
| [SKILL-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-07) | P1 | Implementation | Apply pierce and chain supports to attack projectiles | — |
| [SKILL-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-08) | P2 | Implementation | Resolve forked projectiles without repeated hits | SKILL-07 |
| [SKILL-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-09) | P1 | Implementation | Apply support speed to projectile travel | — |
| [SKILL-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-10) | P1 | Implementation | Apply minion supports per summoning skill | — |
| [SKILL-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-11) | P1 | Implementation | Refresh minion definitions after a gem upgrade | — |
| [SKILL-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-12) | P0 | Implementation | Reconcile Spirit reservations after gear changes | — |
| [SKILL-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-13) | P0 | Regression | Grant Reflection from the identified Echo sword | — |
| [SKILL-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-14) | P0 | Regression | Save a gem upgrade together with the uncut gem it spends | SKILL-04, SAVE-11 |
| [SKILL-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-15) | P1 | Investigation | Trace a targeted Spark when its target dies before release | — |
| [SKILL-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-16) | P1 | Regression | Bound projectile creation beside a diagonal wall | — |
| [SKILL-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-17) | P1 | Investigation | Separate a piercing bolt’s final impact from its explosion | — |
| [SKILL-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-18) | P1 | Regression | Sample delayed spell targets at detonation | — |
| [SKILL-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-19) | P1 | Investigation | Resolve equal-distance Arc targets consistently | — |
| [SKILL-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-20) | P1 | Regression | Handle an empty pulse between orb chains | SKILL-19 |
| [SKILL-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-21) | P1 | Investigation | Re-enter a burning wall during an existing burn | — |
| [SKILL-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-22) | P1 | Regression | Count storm pulses through a long update | — |
| [SKILL-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-23) | P1 | Investigation | Trace simultaneous Contagion spread to one survivor | — |
| [SKILL-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-24) | P1 | Investigation | Follow a bomb through target movement and death | — |
| [SKILL-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-25) | P1 | Regression | End a channel when the next interval is unaffordable | — |
| [SKILL-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-26) | P1 | Regression | Exclude over-level targets from a delayed curse | — |
| [SKILL-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-27) | P1 | Regression | Keep a replacement curse after the old timer expires | SKILL-26 |
| [SKILL-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-28) | P1 | Investigation | Measure fire damage when a curse lands during projectile flight | — |
| [SKILL-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-29) | P1 | Regression | Prevent two summons from consuming the same corpse | — |
| [SKILL-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-30) | P1 | Regression | Retarget a minion after its nearest enemy dies | — |
| [SKILL-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-31) | P1 | Regression | Release monster aggro when a temporary minion expires | — |
| [SKILL-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-32) | P1 | Investigation | Trace Bone Offering when the chosen skeleton disappears | — |
| [SKILL-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-33) | P1 | Investigation | Measure Herald of Ash at the overkill threshold | — |
| [SKILL-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-34) | P1 | Regression | Trace Infernal Cry through a refused attack | — |
| [SKILL-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-35) | P1 | Live check | See the spears of Spearfield in a local session | — |
| [SKILL-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-36) | P2 | Implementation | Let a spectre use one skill of its monster | — |
| [SKILL-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-37) | P2 | Implementation | Give Manifest Weapon its attack by weapon type | — |
| [SKILL-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-38) | P2 | Implementation | Overgrow plants that enter the player’s Presence | — |
| [SKILL-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-39) | P2 | Implementation | Enter Blood Stance from a consumed Parry | — |
| [SKILL-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-40) | P1 | Implementation | Stop a running trap at walls skipped by a long tick | — |
| [SKILL-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-41) | P1 | Investigation | Track a delayed trap's first proximity check through a rearm | — |
| [SKILL-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-42) | P1 | Regression | Resolve a cluster bomb's fuse and an external detonator in one tick | — |
| [SKILL-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-43) | P1 | Investigation | Trace Weaver's Trap with only some inner skills ready | — |
| [SKILL-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-44) | P1 | Regression | Trim excess traps before triggering them at plan expiry | — |
| [SKILL-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-45) | P1 | Investigation | Compare scrap generation across trap detonation routes | — |
| [SKILL-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-46) | P1 | Regression | Reset Chain Reaction between two stealth breaks in one fight | — |
| [SKILL-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-47) | P1 | Investigation | Reapply Grasp of Darkness to a target already immobilised | — |
| [SKILL-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-48) | P1 | Investigation | Resolve a laid trap after its gem slot is reused | — |
| [SKILL-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-49) | P1 | Regression | Filter calculated traps by both arming time and detonator coverage | — |
| [SKILL-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-50) | P1 | Investigation | Follow an airborne trap when the throwing action is cancelled | — |
| [SKILL-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-51) | P1 | Implementation | Check the meta totem body before consuming placement costs | — |
| [SKILL-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-52) | P1 | Regression | Rotate past an unaffordable spell on a working totem | — |
| [SKILL-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-53) | P1 | Investigation | Compare a standing totem's skill list with live socket edits | — |
| [SKILL-54](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-54) | P1 | Investigation | Trace pending totem attacks when the caster is replaced before contact | — |
| [SKILL-55](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-55) | P1 | Investigation | Trace Cannons Ready when the answering totem cannot pay | — |
| [SKILL-56](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-56) | P1 | Regression | Separate Mortar Cannon placement costs from inner grenade cooldowns | — |
| [SKILL-57](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-57) | P1 | Investigation | Check fallback when the first ready mortar cannot reach a target | — |
| [SKILL-58](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-58) | P1 | Investigation | Track Dark Effigy aggro on nearby enemies with no eligible debuff | — |
| [SKILL-59](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-59) | P1 | Investigation | Observe summon bonuses when Spirit blocks a meta totem | — |
| [SKILL-60](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-60) | P1 | Implementation | Update the casting gem when two capture gems share a type | — |
| [SKILL-61](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-61) | P1 | Investigation | Bind beside an ineligible corpse with a valid neighbour | — |
| [SKILL-62](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-62) | P1 | Investigation | Replace a marked beast's capture gem before it dies | — |
| [SKILL-63](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-63) | P1 | Regression | Resolve two marked beasts dying for the same gem in one update | — |
| [SKILL-64](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-64) | P1 | Investigation | Separate the capture deadline from overlapping hinder durations | — |
| [SKILL-65](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-65) | P1 | Investigation | Resolve unequal copies of a tamed aura for player and minion | — |
| [SKILL-66](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-66) | P1 | Regression | Reconcile two unique beast gems when the earlier slot becomes eligible | — |
| [SKILL-67](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-67) | P1 | Regression | Reserve a percentage-based beast with a flat support cost | — |
| [SKILL-68](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-68) | P1 | Regression | Coordinate a cleric and a spectre claiming the same fallen skeleton | — |
| [SKILL-69](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-69) | P1 | Investigation | Match a cleric's chosen corpse to the remaining revival cost | — |
| [SKILL-70](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-70) | P1 | Regression | Cancel a pending revival when the requested skeleton count drops | — |
| [SKILL-71](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-71) | P1 | Regression | Route a command around a nearer frozen minion | — |
| [SKILL-72](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-72) | P1 | Regression | Cancel a minion command's contact when its actor is gone | — |
| [SKILL-73](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-73) | P1 | Investigation | Resolve Explosive Demise when the selected victim heals | — |
| [SKILL-74](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-74) | P1 | Regression | Enrage fresh reavers without resetting the older group | — |
| [SKILL-75](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-75) | P1 | Regression | Keep Emergency Aid recovery attached to its original companion | — |
| [SKILL-76](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-76) | P1 | Investigation | Measure overlapping companion leech across a change of strongest rate | — |
| [SKILL-77](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-77) | P1 | Investigation | Find a riding weapon when only the third set qualifies | — |
| [SKILL-78](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-78) | P1 | Regression | Release a held Rhoa after the approach route fails | — |
| [SKILL-79](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-79) | P1 | Regression | Retire an obsolete mounting action when the Rhoa is resummoned | — |
| [SKILL-80](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-80) | P1 | Implementation | Require progress when an invocation repeatedly spends energy | — |
| [SKILL-81](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-81) | P1 | Regression | Spend an invocation across unequal spell costs in socket order | — |
| [SKILL-82](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-82) | P1 | Investigation | Account for energy when a triggered spell cannot pay mana | — |
| [SKILL-83](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-83) | P1 | Investigation | Recompute the displayed energy fraction after changing sockets | — |
| [SKILL-84](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-84) | P1 | Regression | Keep excluded inner skills out of an automatic trigger's threshold | — |
| [SKILL-85](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-85) | P1 | Investigation | Release Ritual Cadence's energy lock when the invocation is disabled | — |
| [SKILL-86](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-86) | P1 | Investigation | Separate invocation cooldown ownership from a reused skill slot | — |
| [SKILL-87](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-87) | P1 | Regression | Refund half of the energy actually paid on a discounted invocation | — |
| [SKILL-88](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-88) | P1 | Investigation | Revalidate a queued automatic trigger if its inner spell changes | — |
| [SKILL-89](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-89) | P1 | Implementation | Accrue all elapsed seal intervals before the next cast | — |
| [SKILL-90](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-90) | P1 | Implementation | Detach seal state when a gem leaves a skill slot | — |
| [SKILL-91](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-91) | P1 | Investigation | Reconcile the visible seal count immediately after casting | — |
| [SKILL-92](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-92) | P1 | Investigation | Trace broken seals when repeat timing data is missing | — |
| [SKILL-93](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-93) | P1 | Regression | Spend one Verisium across several eligible infusion requests | — |
| [SKILL-94](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-94) | P1 | Investigation | Trace several delayed pickups competing for one free infusion slot | — |
| [SKILL-95](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-95) | P1 | Regression | Duplicate a remnant's reward without duplicating its return | — |
| [SKILL-96](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-96) | P1 | Regression | Choose the creation type before displaying a converted infusion | — |
| [SKILL-97](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-97) | P1 | Investigation | Track a returning remnant across player death | — |
| [SKILL-98](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-98) | P1 | Investigation | Combine increased pickup range with the edge of a large monster | — |
| [SKILL-99](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-99) | P1 | Regression | Deduplicate Snap proliferation where two branches reconverge | — |
| [SKILL-100](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-100) | P1 | Implementation | Send Ready Stance's spin, projectiles and waves | — |
| [SKILL-101](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-101) | P1 | Implementation | Strike with Engage as far as its lunge and blast reach | — |
| [SKILL-102](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-102) | P1 | Implementation | Start a skill after its weapon set swap | — |
| [SKILL-103](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-103) | P1 | Implementation | Show carried banners' circles and complete the Squire's sword attack | — |
| [SKILL-104](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-104) | P1 | Regression | Spark: measure how far a spark walks at each speed | — |
| [SKILL-105](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-105) | P1 | Regression | Orb of Storms: account for the orb from the release to its first bolt | — |
| [SKILL-106](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-106) | P1 | Regression | Lightning Warp: compare the arrival cell with the target's place | — |
| [SKILL-107](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-107) | P1 | Regression | Incinerate: prove the cone's edges and that fuel is what makes it burn | — |
| [SKILL-108](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-108) | P1 | Investigation | Blink: arrival on uneven ground and next to obstacles | — |
| [SKILL-109](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-109) | P1 | Investigation | Fireball: decide what the infused ring hits beside the struck enemy | — |
| [SKILL-110](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-110) | P1 | Investigation | Ember Fusillade: find where the infused beam starts | — |
| [SKILL-111](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-111) | P1 | Investigation | Firestorm: check which gifts of a fire infusion the cold and lightning storms share | — |
| [SKILL-112](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-112) | P1 | Regression | Living Bomb: early burst, expiry and a target that dies first | — |
| [SKILL-113](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-113) | P1 | Regression | Flame Wall: cover its quality and find the wall's real width | — |
| [SKILL-114](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-114) | P2 | Implementation | Flameblast: choose a Solar Orb by direction with a gamepad | — |
| [SKILL-115](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-115) | P1 | Investigation | Arc: replace the assumed chain reach | — |
| [SKILL-116](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-116) | P1 | Investigation | Ball Lightning: match each ball of a cast with its detached action | — |
| [SKILL-117](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-117) | P1 | Investigation | Lightning Conduit: the bolts past one for each enemy | — |
| [SKILL-118](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-118) | P1 | Investigation | Mana Tempest: leave, linger and come back | — |
| [SKILL-119](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-119) | P1 | Investigation | Frostbolt: the burst at the end of its range and its Chilled Ground | — |
| [SKILL-120](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-120) | P1 | Investigation | Frost Bomb: a weaker Exposure and the frost that stays on the ground | — |
| [SKILL-121](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-121) | P1 | Regression | Ice Nova: start from a Frostbolt that is about to end | — |
| [SKILL-122](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-122) | P1 | Regression | Comet: the echo of its quality together with infusions | — |
| [SKILL-123](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-123) | P1 | Investigation | Frost Wall: where the crystals stand and what breaks them | — |
| [SKILL-124](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-124) | P1 | Investigation | Frost Darts: delay the explosion and the chunks as the client does | — |
| [SKILL-125](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-125) | P1 | Investigation | Eye of Winter: how near an orb must be, and the first shard | — |
| [SKILL-126](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-126) | P1 | Investigation | Snap on a Frostbolt: infusion, ailments and a bolt used twice | — |
| [SKILL-127](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-127) | P1 | Regression | Temporal Chains: slow the expiry of effects that start before and after it | — |
| [SKILL-128](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-128) | P1 | Regression | Elemental Weakness: replace it while its hits are on the way | — |
| [SKILL-129](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-129) | P1 | Regression | Arctic Armour: two attackers inside one cooldown | — |
| [SKILL-130](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-130) | P1 | Regression | Elemental Conflux: a spell cast in one element that lands in the next | — |
| [SKILL-131](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-131) | P1 | Regression | Archmage: maximum mana that changes between the cost and the hit | — |
| [SKILL-132](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-132) | P1 | Regression | Convalescence: a full shield, death and its held cooldown | — |
| [SKILL-133](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-133) | P1 | Regression | Mana Remnants: a critical hit that also kills | — |
| [SKILL-134](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-134) | P1 | Regression | Siphon Elements: one hit that gives several ailments | — |
| [SKILL-135](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-135) | P1 | Investigation | Spirits of Solerai: which spells bring one, and the limit | — |
| [SKILL-136](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-136) | P1 | Regression | Cast on Elemental Ailment: energy past the maximum and from several enemies | — |
| [SKILL-137](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-137) | P1 | Regression | Barrier Invocation: energy from partial and over-killing shield damage | — |
| [SKILL-138](https://github.com/TheEvilLarry/ExileX2/blob/tracker/SKILL.md#skill-138) | P1 | Investigation | Elemental Invocation: energy that its spells cannot use | — |

### [Combat & movement](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [COMBAT-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-01) | P0 | Implementation | Mitigate converted attack damage by type | — |
| [COMBAT-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-02) | P1 | Implementation | Respect linked accuracy modifiers on attacks | — |
| [COMBAT-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-03) | P1 | Regression | Test shield block and evasion in one encounter | — |
| [COMBAT-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-04) | P1 | Regression | Test leech across tick sizes and pool limits | — |
| [COMBAT-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-05) | P1 | Regression | Check held attacks across overlapping interruptions | — |
| [COMBAT-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-06) | P1 | Regression | Test crossbow reload and swap boundaries | — |
| [COMBAT-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-07) | P1 | Investigation | Measure walking speed during mobile attacks | — |
| [COMBAT-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-08) | P2 | Implementation | Resolve conditional dodge roll distance | — |
| [COMBAT-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-09) | P1 | Implementation | Preserve charge credit when an attack misses | — |
| [COMBAT-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-10) | P1 | Regression | Compare life recovery across uneven ticks | — |
| [COMBAT-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-11) | P1 | Investigation | Check a well refill during flask recovery | COMBAT-10 |
| [COMBAT-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-12) | P1 | Regression | Check charm reactivation at the expiry boundary | — |
| [COMBAT-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-13) | P1 | Regression | Measure resistance after a charm wears off | COMBAT-12 |
| [COMBAT-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-14) | P1 | Regression | Release movement while stunned | — |
| [COMBAT-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-15) | P1 | Investigation | Trace a parry cancelled before its end event | — |
| [COMBAT-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-16) | P1 | Regression | Separate buildup messages for simultaneous targets | — |
| [COMBAT-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-17) | P1 | Regression | Expire overlapping ground effects independently | — |
| [COMBAT-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-18) | P1 | Investigation | Measure damage while crossing a ground boundary | — |
| [COMBAT-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-19) | P1 | Regression | Release sprint on the transition tick | — |
| [COMBAT-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-20) | P1 | Regression | Replan a click after a steered roll near a wall | — |
| [COMBAT-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-21) | P1 | Investigation | Recheck mana when a queued cast becomes ready | — |
| [COMBAT-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-22) | P1 | Regression | Expire a queued use during a stun | — |
| [COMBAT-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-23) | P1 | Regression | Release a redirected click on a multi-leg path | — |
| [COMBAT-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-24) | P1 | Investigation | Check attack timing after removing the off hand | — |
| [COMBAT-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-25) | P1 | Investigation | Bound poison spread when two bursts share a victim | — |
| [COMBAT-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-26) | P1 | Investigation | Trace a gas cloud after its initial target dies | — |
| [COMBAT-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-27) | P1 | Regression | Award one kill for a cull and a pending hit | — |
| [COMBAT-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-28) | P1 | Regression | Cross several level thresholds in one kill | — |
| [COMBAT-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-29) | P1 | Regression | Apply the map death penalty once per death | — |
| [COMBAT-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-30) | P1 | Regression | Carry evasion surplus through a guaranteed hit | — |
| [COMBAT-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-31) | P1 | Investigation | Trace evasion across a mid-fight gear change | COMBAT-30 |
| [COMBAT-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-32) | P1 | Regression | Recompute resistance penalties on a level boundary crossing | — |
| [COMBAT-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-33) | P1 | Investigation | Measure penetration against overcapped resistance | — |
| [COMBAT-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-34) | P1 | Regression | Check armour at the physical reduction ceiling | — |
| [COMBAT-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-35) | P1 | Regression | Restart shield recharge after damage during recovery | — |
| [COMBAT-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-36) | P1 | Regression | Discard fractional life regeneration at full life | — |
| [COMBAT-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-37) | P1 | Investigation | Measure chill intensity separately from chill duration | — |
| [COMBAT-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-38) | P1 | Investigation | Resolve a large target straddling the inner edge of a ring | — |
| [COMBAT-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-39) | P1 | Regression | Sweep a sector across the angle wrap point | — |
| [COMBAT-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-40) | P1 | Regression | Check rectangular attacks against a diagonal end cap | — |
| [COMBAT-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-41) | P1 | Investigation | Determine how scaling moves an offset attack origin | — |
| [COMBAT-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-42) | P1 | Regression | Leave a wall slide when the obstruction ends | — |
| [COMBAT-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-43) | P1 | Regression | Restore collision after escaping an invalid start cell | — |
| [COMBAT-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-44) | P1 | Investigation | Replan when the next path leg becomes obstructed | — |
| [COMBAT-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-45) | P1 | Investigation | Compare reachability in narrow dead ends across search modes | — |
| [COMBAT-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-46) | P1 | Regression | Resolve the same animation key on rigs with different fallbacks | — |
| [COMBAT-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-47) | P1 | Investigation | Trace contact selection across a chained animation with a silent part | — |
| [COMBAT-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-48) | P1 | Investigation | Order contacts sharing an animation timestamp | — |
| [COMBAT-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-49) | P1 | Regression | Separate facing rotation from sweep rotation for offset contacts | — |
| [COMBAT-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-50) | P1 | Implementation | Let shielded monsters block hits | — |
| [COMBAT-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-51) | P2 | Investigation | Scale monster accuracy by monster type | — |
| [COMBAT-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-52) | P1 | Investigation | Land arrow damage when the drawn arrow arrives | — |
| [COMBAT-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-53) | P1 | Investigation | Count position corrections during a fight | — |
| [COMBAT-54](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-54) | P1 | Investigation | Attribute recoup only to the time since each contributing hit | — |
| [COMBAT-55](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-55) | P1 | Regression | Keep the duration chosen by each recoup grant when gear changes | — |
| [COMBAT-56](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-56) | P1 | Investigation | Account for typed recoup after a companion takes part of a mixed hit | — |
| [COMBAT-57](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-57) | P1 | Investigation | Pay the weaker leech for the interval before a stronger one starts | — |
| [COMBAT-58](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-58) | P1 | Regression | Route pending leech when its conversion to shield changes | — |
| [COMBAT-59](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-59) | P1 | Regression | Combine Restraint and Petrified Blood on the same life loss | — |
| [COMBAT-60](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-60) | P1 | Investigation | Check for unpaid wounds after death from a different hit | — |
| [COMBAT-61](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-61) | P1 | Regression | Replace a partly consumed guard with a stronger short grant | — |
| [COMBAT-62](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-62) | P1 | Regression | Separate guard, shield, mana and lethal ward on one hit | — |
| [COMBAT-63](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-63) | P1 | Regression | Carry a ward deficit through two changes of maximum and a refill | — |
| [COMBAT-64](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-64) | P1 | Investigation | Trace a lethal Corrupted Blood surcharge with ward remaining | — |
| [COMBAT-65](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-65) | P1 | Investigation | Re-evaluate the Petrified Blood threshold after changing maximum life | — |
| [COMBAT-66](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-66) | P1 | Investigation | Cross a periodic ward guard deadline during a stalled beat | — |
| [COMBAT-67](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-67) | P1 | Regression | Calculate an ending flask’s guard from ward left after a skill cost | — |
| [COMBAT-68](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-68) | P1 | Regression | Interrupt wardless flask life loss by regaining one point of ward | — |
| [COMBAT-69](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-69) | P1 | Regression | Apply active block direction independently of projectile reach | — |
| [COMBAT-70](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-70) | P1 | Regression | Spend one Magma Barrier imbuement across simultaneous blocks | — |
| [COMBAT-71](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-71) | P1 | Investigation | Reconcile predicted life drain with a shield absorbing damage over time | — |
| [COMBAT-72](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-72) | P1 | Regression | Recheck a predicted damage-over-time death after a last-moment heal | — |
| [COMBAT-73](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-73) | P1 | Investigation | Recreate a draining enemy after it leaves visibility | — |
| [COMBAT-74](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-74) | P1 | Investigation | Trace chain eligibility and distance on the first child of a split | — |
| [COMBAT-75](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-75) | P1 | Regression | Share struck objects without sharing future shotgun hits | — |
| [COMBAT-76](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-76) | P1 | Investigation | Decide whether a returning projectile may turn again after a fork | — |
| [COMBAT-77](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-77) | P1 | Regression | Reserve a chain target for a sibling only while its leg is live | — |
| [COMBAT-78](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-78) | P1 | Regression | Spend a terrain bounce separately from the next enemy chain | — |
| [COMBAT-79](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-79) | P1 | Investigation | Reconcile a frozen-target fork with a skill that forbids forks | — |
| [COMBAT-80](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-80) | P1 | Regression | Keep existing projectile budgets when a Gambleshot roll is blocked | — |
| [COMBAT-81](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-81) | P1 | Investigation | Compare Mana Tempest copy targets after the parent pierced an enemy | — |
| [COMBAT-82](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-82) | P2 | Regression | Fill spare split directions only after assigning nearby targets | — |
| [COMBAT-83](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-83) | P1 | Investigation | Compare the range left to ordinary and empowered split arrows | — |
| [COMBAT-84](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-84) | P1 | Investigation | Recheck player knockback protection between announcement and contact | — |
| [COMBAT-85](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-85) | P1 | Investigation | Resolve opposing queued pushes landing at the same instant | — |
| [COMBAT-86](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-86) | P1 | Regression | Scale forced travel time to the last cell before a fixed body | — |
| [COMBAT-87](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-87) | P1 | Regression | Make space for the player past an owned minion during a shove | — |
| [COMBAT-88](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-88) | P1 | Investigation | Defer a shove into a frozen clip until the first advancing step | — |
| [COMBAT-89](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-89) | P1 | Regression | Change reporter ownership halfway through a monster crossing | — |
| [COMBAT-90](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-90) | P1 | Regression | Stop a carrying swing when its attacker dies between frames | — |
| [COMBAT-91](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-91) | P1 | Regression | Check a follower’s first clear charge step after a blocked group launch | — |
| [COMBAT-92](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-92) | P1 | Investigation | Resolve two charge leaders competing for one delayed follower | — |
| [COMBAT-93](https://github.com/TheEvilLarry/ExileX2/blob/tracker/COMBAT.md#combat-93) | P1 | Regression | Clip an emergence push when the player and boss share an origin | — |

### [Passives & ascendancy](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [BUILD-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-01) | P0 | Implementation | Use only active weapon-set passives in combat | — |
| [BUILD-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-02) | P0 | Implementation | Validate passive nodes and attribute choices | — |
| [BUILD-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-03) | P1 | Implementation | Prevent passive refunds that overdraw a point pool | — |
| [BUILD-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-04) | P1 | Implementation | Check eligibility before changing ascendancy | — |
| [BUILD-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-05) | P2 | Implementation | Connect the trial altar to ascendancy selection | BUILD-04 |
| [BUILD-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-06) | P1 | Implementation | Apply passive damage across attack routes | BUILD-01 |
| [BUILD-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-07) | P2 | Investigation | Identify secondary passive-tree choice flows | — |
| [BUILD-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-08) | P1 | Regression | Apply a quest point award once across repeated dialogue | — |
| [BUILD-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-09) | P1 | Regression | Refresh the sheet and tree for a mixed quest reward | BUILD-08 |
| [BUILD-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-10) | P1 | Regression | Refund a bridge after opening a second passive route | BUILD-02 |
| [BUILD-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-11) | P1 | Regression | Keep weapon-specific routes separate during refunds | BUILD-10, BUILD-01 |
| [BUILD-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-12) | P1 | Investigation | Recalculate a full refund after a level change | BUILD-03 |
| [BUILD-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-13) | P1 | Regression | Recheck gem eligibility on attribute reselection | BUILD-02, SKILL-05 |
| [BUILD-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-14) | P1 | Investigation | Read a saved tree with a missing node definition | — |
| [BUILD-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-15) | P1 | Regression | Rebuild a saved ascendancy with both weapon branches | BUILD-04 |
| [BUILD-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-16) | P1 | Regression | Refresh active weapon damage across identical bases | BUILD-01, ITEM-10 |
| [BUILD-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-17) | P1 | Investigation | Measure energy shield when a gear swap lowers its cap | — |
| [BUILD-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-18) | P1 | Regression | Restore weapon-granted actions after an empty-set swap | — |
| [BUILD-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-19) | P1 | Regression | Keep off-hand pairing rules consistent across input devices | — |
| [BUILD-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-20) | P1 | Regression | Rebuild charge consumption after removing a support | — |
| [BUILD-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-21) | P1 | Investigation | Check temporary sword levels at a missing gem level | SKILL-04 |
| [BUILD-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-22) | P1 | Regression | Transfer a support to eligible and incompatible skills | — |
| [BUILD-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-23) | P1 | Investigation | Measure active charges when a swap lowers the maximum | BUILD-01 |
| [BUILD-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-24) | P1 | Investigation | Measure recovery after removing a cooldown support | BUILD-22 |
| [BUILD-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-25) | P1 | Investigation | Track stored uses across a temporary weapon swap | BUILD-18 |
| [BUILD-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-26) | P1 | Implementation | Protect descendants when moving a shared bridge onto one weapon set | — |
| [BUILD-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-27) | P1 | Regression | Keep the incumbent mastery when a lower graph ID competes for its set | — |
| [BUILD-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-28) | P1 | Investigation | Trace an extra attribute choice after its provider is refunded | — |
| [BUILD-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-29) | P1 | Regression | Count a remaining alternative source of an unlock during reselection | — |
| [BUILD-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-30) | P1 | Regression | Normalize conflicting passive metadata into a stable save | — |
| [BUILD-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-31) | P1 | Investigation | Load an intact passive graph after its selected option disappears | — |
| [BUILD-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-32) | P1 | Investigation | Measure collateral removals during a partial weapon point shortfall | — |
| [BUILD-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-33) | P1 | Implementation | Use tree refund factors for session charges and branch changes | — |
| [BUILD-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-34) | P1 | Investigation | Remove the third weapon set while it is active and allocated | — |
| [BUILD-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-35) | P1 | Regression | Retain a supported grant until its last passive source goes | — |
| [BUILD-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-36) | P1 | Investigation | Evaluate replacement overrides before releasing granted supports | — |
| [BUILD-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-37) | P1 | Investigation | Compare the two sources of granted passive points | — |
| [BUILD-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-38) | P1 | Implementation | Count an ascendancy node marked both free and optional only once | — |
| [BUILD-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-39) | P1 | Investigation | Trace a saved passive that conflicts with the active quest relic | — |
| [BUILD-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-40) | P2 | Implementation | Send one consistent passive tree per altar choice | — |
| [BUILD-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-41) | P2 | Implementation | Hide unselectable placeholder classes from the ascendancy command | — |
| [BUILD-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-42) | P1 | Regression | Preserve an explicit selection across class and variant overrides | — |
| [BUILD-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-43) | P1 | Investigation | Recount support colours when a granted skill is removed | — |
| [BUILD-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-44) | P2 | Regression | Rebuild evicted passive modifier entries after equal-size edits | — |
| [BUILD-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-45) | P1 | Regression | Let overlapping stat sources survive removal of one passive | — |
| [BUILD-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-46) | P1 | Investigation | Audit shared rune limits across tattoos and removable gear | — |
| [BUILD-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-47) | P1 | Regression | Keep a tattoo when a masterwork upgrade is ineligible | — |
| [BUILD-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-48) | P1 | Regression | Toggle Bonded effects on a tattoo with no ordinary modifiers | — |
| [BUILD-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-49) | P1 | Investigation | Reconcile tattoos restored after a catalogue eligibility change | — |
| [BUILD-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-50) | P1 | Regression | Close just the bonus coin slots on a passive refund | — |
| [BUILD-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-51) | P2 | Regression | Handle an incomplete pair of coin affixes at boss death | — |
| [BUILD-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-52) | P1 | Investigation | Recheck a saved coin's level gate after re-entry | — |
| [BUILD-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-53) | P1 | Regression | Update the coin bonus per rune when tattoos become dormant | — |
| [BUILD-54](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-54) | P1 | Regression | Release one of two overlapping disconnected-passive grants | — |
| [BUILD-55](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-55) | P1 | Investigation | Compare direct jewel replacement with an equivalent in-place reroll | — |
| [BUILD-56](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-56) | P1 | Implementation | Refresh a non-unique jewel's reach when the active set changes | — |
| [BUILD-57](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-57) | P1 | Investigation | Distinguish an inactive allocation from an unallocated passive for jewel copying | — |
| [BUILD-58](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-58) | P1 | Investigation | Order competing elemental transformations on one passive | — |
| [BUILD-59](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-59) | P2 | Implementation | Keep radius scans valid for unsorted distance rows | — |
| [BUILD-60](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-60) | P1 | Regression | Align ring boundaries for radius bonuses and disconnected allocation | — |
| [BUILD-61](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-61) | P1 | Investigation | Trace radius additions before and after a timeless conquest | — |
| [BUILD-62](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-62) | P1 | Regression | Select timeless replacements within the declared revision window | — |
| [BUILD-63](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-63) | P1 | Regression | Count one multi-tag item toward two jewel affinities | — |
| [BUILD-64](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-64) | P1 | Regression | Refresh mixed Grand Spectrum bonuses after removing one jewel | — |
| [BUILD-65](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BUILD.md#build-65) | P1 | Investigation | Check unique limits when identifying an already socketed jewel | — |

### [Monsters & bosses](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [BOSS-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-01) | P0 | Implementation | Track the three Red Vale Rust Kings independently | — |
| [BOSS-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-02) | P1 | Regression | Interrupt the Miller’s summoning roar | — |
| [BOSS-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-03) | P1 | Investigation | Measure the Miller’s charge contact and landing | — |
| [BOSS-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-04) | P0 | Live check | Verify Geonor’s transformation and final kill credit | — |
| [BOSS-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-05) | P1 | Regression | Test hits across Ketzuli’s intermissions | — |
| [BOSS-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-06) | P1 | Implementation | Apply a timed monster curse to the player | — |
| [BOSS-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-07) | P1 | Investigation | Check 1.0 monster packs with Preload | — |
| [BOSS-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-08) | P2 | Implementation | Support a rare monster’s Hinder aura | — |
| [BOSS-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-09) | P1 | Regression | Finish a rare-monster map after portal travel | — |
| [BOSS-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-10) | P2 | Investigation | Audit Act 4 and pinnacle boss placement | — |
| [BOSS-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-11) | P1 | Investigation | Trace aggro after a distant hit and retreat | — |
| [BOSS-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-12) | P1 | Regression | Pause a melee swing before contact | — |
| [BOSS-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-13) | P1 | Regression | Apply two hits across energy shield depletion | — |
| [BOSS-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-14) | P1 | Regression | Reconcile a walking monster at a leg change | — |
| [BOSS-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-15) | P1 | Regression | Resume pursuit when a blocking body leaves | — |
| [BOSS-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-16) | P1 | Investigation | Measure pursuit around a moving corner target | — |
| [BOSS-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-17) | P1 | Regression | Order deferred life updates from two attackers | — |
| [BOSS-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-18) | P1 | Regression | Cross the emergence radius repeatedly | — |
| [BOSS-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-19) | P1 | Regression | Resolve a lethal hit during a lurking monster’s rise | BOSS-18 |
| [BOSS-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-20) | P1 | Investigation | Check a projectile against a target crossing its line | — |
| [BOSS-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-21) | P1 | Investigation | Switch from a ranged windup to melee distance | — |
| [BOSS-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-22) | P1 | Regression | Remove an allied aura when its owner dies | — |
| [BOSS-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-23) | P1 | Investigation | Trace an ally between two aura sources | BOSS-22 |
| [BOSS-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-24) | P1 | Regression | Create one death ground for simultaneous lethal hits | — |
| [BOSS-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-25) | P1 | Regression | Check curse rejection on a mixed pack | — |
| [BOSS-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-26) | P1 | Regression | Place a pack beside a narrow arrival corridor | BOSS-07 |
| [BOSS-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-27) | P1 | Investigation | Cross two phase thresholds with one hit | — |
| [BOSS-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-28) | P1 | Regression | Reset Beira during the wolf revive wave | — |
| [BOSS-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-29) | P1 | Investigation | Track Beira’s moving frost waves through a reset | — |
| [BOSS-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-30) | P1 | Investigation | Check Rathbreaker’s pack on a lethal threshold crossing | — |
| [BOSS-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-31) | P1 | Investigation | Trace placement priority when several bosses compete for one vacated spot | — |
| [BOSS-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-32) | P1 | Regression | Avoid reserving room markers for preplaced boss forms | BOSS-31 |
| [BOSS-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-33) | P1 | Regression | Suppress duplicate introduction effects on repeated arena entry | — |
| [BOSS-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-34) | P1 | Investigation | Trace the Devourer’s burrow when the player moves before contact | — |
| [BOSS-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-35) | P1 | Investigation | Check a retreat teleport against an enclosed arena edge | — |
| [BOSS-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-36) | P1 | Investigation | Keep a vine cascade aligned while the caster turns | — |
| [BOSS-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-37) | P1 | Investigation | Trace a volatile tree destroyed before its emergence clip ends | — |
| [BOSS-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-38) | P1 | Regression | Exhaust the Rust King’s dormant soldiers midway through a summon | — |
| [BOSS-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-39) | P1 | Regression | Check Candlemass barrage ownership across overlapping flights | — |
| [BOSS-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-40) | P1 | Regression | Match triggered waves to irregular animation contacts | — |
| [BOSS-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-41) | P1 | Regression | Isolate a supported trigger beside an undecoded row | — |
| [BOSS-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-42) | P1 | Regression | Separate cooldown state for campaign copies of a boss | — |
| [BOSS-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-43) | P1 | Investigation | Trace a locked move already in progress at phase change | — |
| [BOSS-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-44) | P1 | Investigation | Track Doryani’s target identity at the mech handoff | — |
| [BOSS-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-45) | P1 | Regression | Preserve summon identity across indirect monster references | — |
| [BOSS-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-46) | P2 | Investigation | Distinguish boss event lines from move-specific lines | — |
| [BOSS-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-47) | P2 | Investigation | Classify a late boss move with a missing gameplay event | — |
| [BOSS-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-48) | P1 | Regression | Count triggered damage once when the payload has no action | BOSS-47 |
| [BOSS-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-49) | P2 | Regression | Keep map-specific boss scaling out of campaign copies | — |
| [BOSS-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-50) | P1 | Regression | Register a formerly trigger-only boss once it gains a selectable action | — |
| [BOSS-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-51) | P1 | Implementation | Hold the player behind a boss’s force field | — |
| [BOSS-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-52) | P1 | Implementation | Turn a player to stone who looks at Diamora | — |
| [BOSS-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-53) | P2 | Implementation | Let Torvian’s mages charge his holy beam | — |
| [BOSS-54](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-54) | P2 | Investigation | Raise the totems of Tavakai’s second arena | — |
| [BOSS-55](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-55) | P2 | Implementation | Send Caelus’s tracking sword after the player | — |
| [BOSS-56](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-56) | P2 | Implementation | Offer the shield against Paulius’s Mace of the Gods | — |
| [BOSS-57](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-57) | P2 | Implementation | Play Magnus’s performance with his bells | — |
| [BOSS-58](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-58) | P2 | Implementation | Give Lumerius’s donuts their cover and their end | — |
| [BOSS-59](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-59) | P2 | Regression | Swing Ekbab’s attacks along his own heading | — |
| [BOSS-60](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-60) | P1 | Investigation | Read boss arena sizes from their rooms | — |
| [BOSS-61](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-61) | P1 | Regression | Reach every Act 4 and Act 5 boss with a melee character | — |
| [BOSS-62](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-62) | P1 | Regression | Choose a healing target by missing life share across unequal allies | — |
| [BOSS-63](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-63) | P1 | Regression | Resolve a travelling heal after the caster dies | — |
| [BOSS-64](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-64) | P1 | Regression | Integrate overlapping monster recovery effects through a late tick | — |
| [BOSS-65](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-65) | P1 | Investigation | Measure monster recovery on a moving edge of consecrated ground | — |
| [BOSS-66](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-66) | P1 | Regression | Clear freeze without shortening an unrelated monster action lock | — |
| [BOSS-67](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-67) | P1 | Regression | Restart a healing nova warning after the player leaves its range | — |
| [BOSS-68](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-68) | P1 | Regression | Keep a damaged shield’s recharge delay across an aura increase | — |
| [BOSS-69](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-69) | P1 | Regression | Resume a partially recharged monster shield after leaving sight | — |
| [BOSS-70](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-70) | P1 | Regression | Consume a corpse during its ground warning without targeting a missing object | — |
| [BOSS-71](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-71) | P1 | Regression | Keep elemental hit feedback when a block removes the physical part | — |
| [BOSS-72](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-72) | P1 | Regression | Consume a fallen pack member before the rare can revive it | — |
| [BOSS-73](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-73) | P1 | Regression | Place a moving monster’s ground trail at the previous qualifying position | — |
| [BOSS-74](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-74) | P1 | Investigation | Resolve immunity after two rare pulses choose the same ally | — |
| [BOSS-75](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-75) | P1 | Regression | Catch moving allies once per growing regeneration wave | — |
| [BOSS-76](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-76) | P1 | Investigation | Compare healing nova dispatch with and without a matching helper | — |
| [BOSS-77](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-77) | P1 | Regression | Resume the weaker mana siphon after the strongest ring leaves | — |
| [BOSS-78](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-78) | P1 | Regression | Reuse the only dormant mirage without spending cooldown on a failed spawn | — |
| [BOSS-79](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-79) | P1 | Regression | Limit a moving helper blast to its first intersecting band | — |
| [BOSS-80](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-80) | P1 | Investigation | Trace an essence orb’s remaining work after its helper vanishes | — |
| [BOSS-81](https://github.com/TheEvilLarry/ExileX2/blob/tracker/BOSS.md#boss-81) | P1 | Regression | Aim an essence nova from a fixed orb at a moving bearer | — |

### [Vendors & stash](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [TRADE-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-01) | P1 | Implementation | Quote skill gems by their level and quality | — |
| [TRADE-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-02) | P2 | Investigation | Account for granted skills in vendor valuations | TRADE-01 |
| [TRADE-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-03) | P1 | Implementation | Keep sale acceptance tied to the displayed quote | — |
| [TRADE-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-04) | P1 | Implementation | Use partial stacks when planning multi-item payouts | — |
| [TRADE-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-05) | P1 | Investigation | Keep buyback consistent across both sale routes | — |
| [TRADE-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-06) | P1 | Regression | Keep vendor stock isolated across character changes | — |
| [TRADE-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-07) | P1 | Regression | Validate unique and waystone pages after folder edits | — |
| [TRADE-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-08) | P2 | Investigation | Define where local merchant proceeds should appear | TRADE-04 |
| [TRADE-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-09) | P1 | Investigation | Refresh vendor stock while an old window is open | — |
| [TRADE-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-10) | P1 | Regression | Replay a purchase after the last stock line sells | SAVE-03 |
| [TRADE-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-11) | P1 | Regression | Cancel a sale after moving another item into its return cell | — |
| [TRADE-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-12) | P1 | Investigation | Disenchant into a nearly full shard stack | TRADE-04 |
| [TRADE-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-13) | P1 | Investigation | Trace affinity fallback when the preferred tab is full | — |
| [TRADE-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-14) | P1 | Regression | Resolve affinity after moving a tab into a folder | TRADE-13 |
| [TRADE-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-15) | P1 | Regression | Switch between guild and personal stash during a transfer | — |
| [TRADE-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-16) | P1 | Investigation | Check tab bundles at the account limit | — |
| [TRADE-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-17) | P1 | Regression | Retry a buyback after clearing backpack space | TRADE-05 |
| [TRADE-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-18) | P1 | Regression | Evict the oldest remaining buyback after a middle purchase | TRADE-05 |
| [TRADE-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-19) | P1 | Investigation | Check bulk buying when a currency stack has only partial room | — |
| [TRADE-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-20) | P1 | Investigation | Route a shared pick action after a reward window closes | — |
| [TRADE-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-21) | P1 | Regression | Keep a gamble outcome tied to its displayed equipment class | — |
| [TRADE-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-22) | P1 | Investigation | Trace a gamble with no eligible unique after filtering | TRADE-21 |
| [TRADE-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-23) | P1 | Investigation | Trace vendor refresh after an item definition disappears | — |
| [TRADE-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-24) | P1 | Regression | Keep renamed premium tab metadata attached to its contents | — |
| [TRADE-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-25) | P1 | Regression | Remove one empty folder without disturbing a second folder | — |
| [TRADE-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-26) | P1 | Regression | Resolve a currency deposit with room in both dedicated and spare cells | — |
| [TRADE-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-27) | P1 | Investigation | Split a large specialized stash stack at the backpack limit | — |
| [TRADE-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-28) | P1 | Regression | Recover guild stash contents after tab capacity returns | — |
| [TRADE-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-29) | P1 | Regression | Use a newly bought character slot at the old account limit | — |
| [TRADE-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-30) | P1 | Regression | Preserve a character save through a rename chain and old-name reuse | — |
| [TRADE-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-31) | P1 | Investigation | Resolve duplicate bundle parts that identify the same cosmetic | — |
| [TRADE-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-32) | P1 | Regression | Cancel a mixed bundle before any grant when the final part is unavailable | — |
| [TRADE-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-33) | P1 | Regression | Keep personal and guild balances separate for paired products | — |
| [TRADE-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-34) | P1 | Regression | Open the middle record of a multi-box grant across re-entry | — |
| [TRADE-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-35) | P1 | Regression | Recompute the remaining prize pool between consecutive openings | TRADE-34 |
| [TRADE-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-36) | P2 | Investigation | Trace an unopened box with no positive prize weight | — |
| [TRADE-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-37) | P1 | Regression | Bring back guild stash items whose cell no longer fits their special tab | — |
| [TRADE-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-38) | P2 | Implementation | Reserve room for the whole price in merchant earnings | — |
| [TRADE-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-39) | P1 | Regression | Bound sales history before the first sale of a new visit | — |
| [TRADE-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-40) | P0 | Regression | Recover the confirmed prefix of a queue of merchant receipts | — |
| [TRADE-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-41) | P1 | Investigation | Trace a price set on the cursor before the item is placed | — |
| [TRADE-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-42) | P1 | Regression | Find a listing space by the entire item footprint | — |
| [TRADE-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-43) | P2 | Investigation | Compare currency order after emptying and refilling earnings | — |
| [TRADE-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-44) | P1 | Regression | Withdraw a saved balance after its currency definition returns | — |
| [TRADE-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-45) | P1 | Regression | Switch the payout destination with unclaimed earnings on file | — |
| [TRADE-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-46) | P1 | Regression | Reject a stale price edit after replacing the listing | — |
| [TRADE-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-47) | P1 | Implementation | Attach vendor stock to an account when its roster first arrives | — |
| [TRADE-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-48) | P1 | Regression | Ignore a late purchase rollback after a stock refresh | — |
| [TRADE-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-49) | P1 | Regression | Isolate vendor stock by explicit shop row after a purchase | — |
| [TRADE-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-50) | P1 | Investigation | Resolve a one-off purchase from two overlapping shop windows | — |
| [TRADE-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-51) | P1 | Regression | Reveal a hidden buyback line when a repurchase frees grid space | — |
| [TRADE-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-52) | P1 | Regression | Validate a purchase aimed at the Titan chest as the passive changes | — |
| [TRADE-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-53) | P1 | Regression | Keep the gambling omen active when the rolled item cannot fit | — |
| [TRADE-54](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-54) | P1 | Regression | Pack the recorded vendor grids around the reserved scroll | — |
| [TRADE-55](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-55) | P2 | Regression | Exercise the separate retention rule for recorded flasks | — |
| [TRADE-56](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-56) | P1 | Investigation | Distinguish adjacent sale windows that reuse a quote revision | — |
| [TRADE-57](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-57) | P1 | Investigation | Compare the visible payout grid with a quote too large to display | — |
| [TRADE-58](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-58) | P0 | Implementation | Commit box records with the debit or prize they represent | — |
| [TRADE-59](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-59) | P0 | Implementation | Carry unknown unopened boxes through a known box update | — |
| [TRADE-60](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-60) | P1 | Implementation | Reject ambiguous box definitions before a purchase | — |
| [TRADE-61](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-61) | P1 | Regression | Retire a return ticket when a box awards the same cosmetic | — |
| [TRADE-62](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-62) | P1 | Investigation | Reconcile an immediate prize record with the next owned list | — |
| [TRADE-63](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-63) | P1 | Implementation | Detect a bundle part whose ID and hash identify different cosmetics | — |
| [TRADE-64](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-64) | P1 | Investigation | Handle a grant provider that fails after bundle preflight | — |
| [TRADE-65](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-65) | P0 | Implementation | Persist a cosmetic and a paid stash expansion as one bundle | — |
| [TRADE-66](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-66) | P1 | Implementation | Publish a character slot purchase only after the save is accepted | — |
| [TRADE-67](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-67) | P1 | Regression | Honour the catalogue owner of a pack with an ambiguous shop ID | — |
| [TRADE-68](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-68) | P2 | Investigation | Compare the filtered catalogue with offline service refusals | — |
| [TRADE-69](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-69) | P1 | Investigation | Recover a special guild stash after disbanding between visits | — |
| [TRADE-70](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-70) | P1 | Implementation | Keep guild membership and metadata unchanged on a rejected save | — |
| [TRADE-71](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-71) | P1 | Regression | Truncate a guild status without splitting a Unicode character | — |
| [TRADE-72](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-72) | P2 | Investigation | Disambiguate the last word of a guild name from a tag | — |
| [TRADE-73](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-73) | P1 | Investigation | Open a guild stash when the saved tab count and type list disagree | — |
| [TRADE-74](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-74) | P1 | Regression | Readdress a guild page when a purchase shifts its list index | — |
| [TRADE-75](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-75) | P1 | Regression | Refuse a guild layout with overlapping page identifiers | — |
| [TRADE-76](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-76) | P1 | Investigation | Trace a guild affinity request past an unusable destination | — |
| [TRADE-77](https://github.com/TheEvilLarry/ExileX2/blob/tracker/TRADE.md#trade-77) | P1 | Regression | Prefer a displayed guild map page only while it can take the waystone | — |

### [Atlas & waystones](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [ATLAS-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-01) | P1 | Implementation | Apply the waystone drop chance modifier | — |
| [ATLAS-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-02) | P2 | Investigation | Define monster potency for map encounters | — |
| [ATLAS-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-03) | P1 | Regression | Keep portal counts correct during rapid re-entry | — |
| [ATLAS-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-04) | P1 | Implementation | Recover a failed Atlas save | — |
| [ATLAS-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-05) | P2 | Regression | Validate sparse biome and map tier tables | — |
| [ATLAS-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-06) | P2 | Live check | Verify the first waystone run in a local session | QUEST-10, ATLAS-03 |
| [ATLAS-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-07) | P1 | Regression | Merge overlapping Atlas completion lists in either order | ATLAS-04 |
| [ATLAS-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-08) | P1 | Regression | Reject a changed Atlas seed without partial updates | ATLAS-07 |
| [ATLAS-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-09) | P1 | Regression | Keep waystone reward modifiers local to the active run | ATLAS-01 |
| [ATLAS-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-10) | P1 | Regression | Complete mixed objectives in opposite kill orders | BOSS-09 |
| [ATLAS-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-11) | P1 | Regression | Check a stale return portal after the last use | ATLAS-03 |
| [ATLAS-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-12) | P1 | Investigation | Audit reachability of outer Atlas islands | — |
| [ATLAS-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-13) | P1 | Regression | Check Atlas coordinates at the zero and one ring limits | — |
| [ATLAS-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-14) | P2 | Investigation | Resolve equal-distance biome seeds across cultures | — |
| [ATLAS-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-15) | P1 | Investigation | Trace cached layouts across changes to map rules | — |
| [ATLAS-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-16) | P1 | Regression | Reveal a shared neighbour only once across two completions | — |
| [ATLAS-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-17) | P1 | Regression | Distinguish a successful leaf completion from a refused replay | ATLAS-16 |
| [ATLAS-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-18) | P1 | Regression | Separate progress for two characters sharing one layout seed | — |
| [ATLAS-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-19) | P1 | Regression | Keep rolled values aligned across incomplete waystone modifiers | — |
| [ATLAS-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-20) | P1 | Regression | Match the charged waystone to the activated tier when several are carried | ATLAS-19 |
| [ATLAS-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-21) | P1 | Regression | Clamp adjusted monster probabilities without changing unrelated rolls | — |
| [ATLAS-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-22) | P1 | Regression | Round fractional pack density only after combining modifiers | — |
| [ATLAS-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-23) | P1 | Regression | Report the current map’s modifiers after returning to the hub | ATLAS-20 |
| [ATLAS-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-24) | P1 | Regression | Keep independent portal budgets for identical map rolls | — |
| [ATLAS-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-25) | P1 | Regression | Complete a node while its map preparation is suspended | — |
| [ATLAS-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-26) | P1 | Regression | Match map activation and kill credit to the live named boss count | — |
| [ATLAS-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-27) | P1 | Regression | Drain a second completion queued behind a failed Atlas write | ATLAS-04 |
| [ATLAS-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-28) | P1 | Investigation | Resolve objective eligibility when rolled and displayed rarities disagree | — |
| [ATLAS-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-29) | P1 | Regression | Validate Atlas save replies against owner and submitted nodes | ATLAS-04 |
| [ATLAS-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-30) | P1 | Regression | Release the map transfer queue after the first assignment throws | ATLAS-03 |
| [ATLAS-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-31) | P1 | Investigation | List what each Abyssal waystone modifier needs | — |
| [ATLAS-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-32) | P1 | Implementation | Give rare monsters the Abyssal modifiers of a waystone | ATLAS-31 |
| [ATLAS-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-33) | P0 | Implementation | Validate the stored Atlas before accepting an inventory debit | — |
| [ATLAS-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-34) | P0 | Regression | Recover a refunded waystone when its old cell and the bag are full | — |
| [ATLAS-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-35) | P1 | Regression | Race a final objective kill against returning the same map’s cost | — |
| [ATLAS-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-36) | P1 | Investigation | Reload a completion while the same map seed remains open | — |
| [ATLAS-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-37) | P1 | Regression | Preserve run numbering when characters reconnect in descending save order | — |
| [ATLAS-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-38) | P1 | Regression | Leave the hub by an existing portal while a new map is being made | — |
| [ATLAS-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-39) | P1 | Investigation | Resolve a waystone crafted during asynchronous seed selection | — |
| [ATLAS-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-40) | P1 | Investigation | Revalidate the layout after the character changes Atlas during preparation | — |
| [ATLAS-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-41) | P1 | Regression | Share one regenerated instance among queued returns to an expired map | — |
| [ATLAS-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-42) | P1 | Regression | Release a misrouted successful transfer before admitting the next map visitor | — |
| [ATLAS-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-43) | P1 | Regression | Let equal map rolls transfer independently for different owners | — |
| [ATLAS-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-44) | P1 | Investigation | Trace prepared strongboxes and prisons when an area seed is reused | — |
| [ATLAS-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-45) | P1 | Regression | Reload a rolled monster stat map without consulting a changed mod table | — |
| [ATLAS-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-46) | P1 | Investigation | Select the final map boss form independently of placement order | — |
| [ATLAS-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-47) | P1 | Investigation | Determine which objective governs a hideout with a named boss | — |
| [ATLAS-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-48) | P2 | Regression | Keep a large Atlas summary consistent as the frontier advances | — |
| [ATLAS-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-49) | P1 | Regression | Combine repeated map locations without shifting biome weights | — |
| [ATLAS-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-50) | P1 | Investigation | Trace conflicting objective text when two map rows reference one area | — |
| [ATLAS-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-51) | P1 | Implementation | Decline an endgame catalogue whose hub cannot be served | — |
| [ATLAS-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/ATLAS.md#atlas-52) | P1 | Implementation | Handle an Atlas weight total wider than a signed integer | — |

### [Client & compatibility](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [CLIENT-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-01) | P0 | Investigation | Pin the 1.0 message ID boundaries | — |
| [CLIENT-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-02) | P1 | Investigation | Verify buff list lengths for 1.0 | — |
| [CLIENT-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-03) | P0 | Regression | Detect mismatched data stages before a playtest | — |
| [CLIENT-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-04) | P1 | Regression | Rejoin the right character after a stale selection | — |
| [CLIENT-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-05) | P2 | Live check | Check the local guild panel and its stash | — |
| [CLIENT-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-06) | P1 | Live check | Publish a tested build compatibility matrix | WORLD-02, CLIENT-03 |
| [CLIENT-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-07) | P0 | Regression | Drive login, Play, movement and rejoin in memory | — |
| [CLIENT-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-08) | P1 | Regression | Drain frame timing debt across consecutive stalls | — |
| [CLIENT-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-09) | P1 | Regression | Release two scheduled player events across a stalled frame | CLIENT-08 |
| [CLIENT-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-10) | P1 | Regression | Preserve a cleared gamepad binding during keyboard edits | — |
| [CLIENT-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-11) | P1 | Regression | Check complete ground item tails on both builds | CLIENT-06 |
| [CLIENT-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-12) | P1 | Regression | Compare checkpoint and NPC interaction fields with trailing components | CLIENT-06 |
| [CLIENT-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-13) | P1 | Regression | Refresh unique weapon art after changing the active set | — |
| [CLIENT-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-14) | P1 | Regression | Keep base art isolated when one unique look is unavailable | — |
| [CLIENT-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-15) | P1 | Regression | Remove a skin while retaining its weapon effect | CLIENT-14 |
| [CLIENT-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-16) | P1 | Regression | Keep list and detail previews aligned across character switches | CLIENT-13 |
| [CLIENT-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-17) | P1 | Regression | Clear one cosmetic-only slot without clearing its neighbour | — |
| [CLIENT-18](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-18) | P1 | Regression | Recompute a shared cosmetic stat after one source leaves | CLIENT-17 |
| [CLIENT-19](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-19) | P2 | Investigation | Recover cosmetic selections after a missing look table | — |
| [CLIENT-20](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-20) | P2 | Regression | Keep pet ownership separate for matching appearances | — |
| [CLIENT-21](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-21) | P2 | Regression | Replace a pet while it is catching up | CLIENT-20 |
| [CLIENT-22](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-22) | P2 | Investigation | Compare pet catch-up under uneven movement updates | — |
| [CLIENT-23](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-23) | P1 | Regression | Preserve class and experience after a variable-length character name | — |
| [CLIENT-24](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-24) | P1 | Regression | Check player stat pairs across a compact count boundary | — |
| [CLIENT-25](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-25) | P1 | Regression | Recompute NPC state when an overriding flag clears | — |
| [CLIENT-26](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-26) | P1 | Regression | Refresh a visible buff into a withheld buff and back | CLIENT-02 |
| [CLIENT-27](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-27) | P1 | Regression | Separate buff cleanup for two corpses consumed at different times | CLIENT-26 |
| [CLIENT-28](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-28) | P1 | Regression | Preserve gamepad defaults after filling one empty action slot | — |
| [CLIENT-29](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-29) | P1 | Regression | Compare absolute and relative re-aim after player movement | — |
| [CLIENT-30](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-30) | P1 | Regression | Re-aim a held action after the target disappears | CLIENT-29 |
| [CLIENT-31](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-31) | P1 | Investigation | Trace a sprint preference change during a held roll | — |
| [CLIENT-32](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-32) | P1 | Regression | Apply town flask refill without changing field behavior | — |
| [CLIENT-33](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-33) | P2 | Live check | Hear every drop sound in a local session | — |
| [CLIENT-34](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-34) | P2 | Live check | Change the loot filter while items lie on the ground | — |
| [CLIENT-35](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-35) | P2 | Investigation | Apply the gamepad targeting setting | — |
| [CLIENT-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-36) | P1 | Implementation | Stand still for a gamepad attack without a target | — |
| [CLIENT-37](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-37) | P1 | Regression | Keep independent flag bits when two skills share a targeting option | — |
| [CLIENT-38](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-38) | P1 | Regression | Decode a single skill bound on both sides of the 32-bit slot boundary | — |
| [CLIENT-39](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-39) | P1 | Investigation | Account for an unknown skill in an occupied slot edit | — |
| [CLIENT-40](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-40) | P1 | Regression | Discard a queued cursor when a touch session takes over before the beat | — |
| [CLIENT-41](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-41) | P1 | Regression | Reset gamepad attack intent on the next keyboard use | — |
| [CLIENT-42](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-42) | P1 | Investigation | Replace a channel while its key release is deferred | — |
| [CLIENT-43](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-43) | P1 | Regression | Put a message behind a frame that spans a pause | — |
| [CLIENT-44](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-44) | P2 | Regression | Keep an ordered snapshot of consecutive client error reports | — |
| [CLIENT-45](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-45) | P1 | Regression | Decode weapon switches after both optional skill fields | — |
| [CLIENT-46](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-46) | P1 | Regression | Resume a nested shop event at a partial wide character | — |
| [CLIENT-47](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-47) | P2 | Regression | Frame an Atlas pin path with a multi-byte point count | — |
| [CLIENT-48](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-48) | P1 | Regression | Cancel a queued frame sender without releasing another turn | — |
| [CLIENT-49](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-49) | P1 | Investigation | Trace commands queued behind exit to character selection | — |
| [CLIENT-50](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-50) | P2 | Regression | Coalesce repeated wake signals without losing queued answers | — |
| [CLIENT-51](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-51) | P1 | Regression | Continue frame numbers on re-entry to the same instance | — |
| [CLIENT-52](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-52) | P1 | Regression | Keep a replacement transfer waiter when the old disconnect sender finishes | — |
| [CLIENT-53](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-53) | P1 | Implementation | Select the last played character from the list being sent | — |
| [CLIENT-54](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-54) | P1 | Regression | Follow a listed character through a rename on another connection | — |
| [CLIENT-55](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-55) | P1 | Regression | Keep request records separate across character creation and deletion | — |
| [CLIENT-56](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-56) | P2 | Investigation | Reconcile restored bar positions with the editable slot range | — |
| [CLIENT-57](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-57) | P2 | Implementation | Name the unreadable version and the old files in one refusal | — |
| [CLIENT-58](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-58) | P2 | Implementation | Detect ambiguous file entries in a stage stamp | — |
| [CLIENT-59](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-59) | P1 | Implementation | Stop a missing experience row from shifting later level thresholds | — |
| [CLIENT-60](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-60) | P1 | Implementation | Match the entire seed when reading a tour failure | — |
| [CLIENT-61](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-61) | P1 | Implementation | Keep a tour retry from inheriting a failure from the previous run | — |
| [CLIENT-62](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-62) | P1 | Regression | Resume a cancelled capture without counting a timeout | — |
| [CLIENT-63](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-63) | P1 | Implementation | Validate tour state before declaring a resumed route finished | — |
| [CLIENT-64](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-64) | P1 | Investigation | Separate an old trace from a new tour miss in the recorded comparison | — |
| [CLIENT-65](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-65) | P1 | Implementation | Count one tour stop once when two sessions report arrival | — |
| [CLIENT-66](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-66) | P2 | Regression | Isolate stream offsets when two recorded connections interleave | — |
| [CLIENT-67](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-67) | P1 | Regression | Redact an unfinished text report when the connection closes | — |
| [CLIENT-68](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-68) | P2 | Regression | Rank the worst delivery gaps separately in adjacent beat reports | — |
| [CLIENT-69](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-69) | P1 | Regression | Serialize simultaneous first entries around the idle collection | — |
| [CLIENT-70](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-70) | P1 | Investigation | Tie queued movement timings to the read that supplied the direction | — |
| [CLIENT-71](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-71) | P1 | Regression | Check every build-bearing file after an accepted stage stamp | — |
| [CLIENT-72](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-72) | P2 | Regression | Limit alignment to candidate starts when a trace repeats its opening | — |
| [CLIENT-73](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-73) | P2 | Regression | Mark the unalignable remainder of a generation comparison | — |
| [CLIENT-74](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-74) | P2 | Regression | Locate graph snapshots in a filtered draw stream after alignment | — |
| [CLIENT-75](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-75) | P1 | Implementation | Qualify a draw match when the trace dropped records | — |
| [CLIENT-76](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-76) | P1 | Implementation | Match repeated doodads by orientation before counting angle differences | — |
| [CLIENT-77](https://github.com/TheEvilLarry/ExileX2/blob/tracker/CLIENT.md#client-77) | P2 | Implementation | Wear a skill effect picked in the cosmetics window | — |

### [Parties & shared areas](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [PARTY-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-01) | P1 | Investigation | Find the server messages that show a party invite | — |
| [PARTY-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-02) | P1 | Implementation | Refuse a party invite to a name that is not online | — |
| [PARTY-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-03) | P1 | Implementation | Keep party membership correct through accept, leave and kick | — |
| [PARTY-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-04) | P1 | Regression | Give two characters of one league the same town | — |
| [PARTY-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-05) | P1 | Investigation | List the area state that belongs to one session | — |
| [PARTY-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-06) | P1 | Implementation | Show a second player standing in the same town | PARTY-04 |
| [PARTY-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-07) | P2 | Implementation | Relay one player’s walk to the other session | PARTY-06 |
| [PARTY-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-08) | P2 | Implementation | Tell a second session about a killed monster | PARTY-04, PARTY-05 |
| [PARTY-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-09) | P2 | Investigation | Trace a trade request between two players | — |
| [PARTY-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-10) | P2 | Implementation | Exchange two trade offers in one saved step | — |
| [PARTY-11](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-11) | P1 | Implementation | Record an invitation to a second online character | — |
| [PARTY-12](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-12) | P1 | Regression | Arbitrate two acceptances for the last party seat | — |
| [PARTY-13](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-13) | P1 | Investigation | Follow an outstanding invitation after joining a different party | — |
| [PARTY-14](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-14) | P1 | Regression | Preserve the identity of a party through a leadership change | — |
| [PARTY-15](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-15) | P2 | Implementation | Let a player decline one pending invitation in the party model | — |
| [PARTY-16](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-16) | P1 | Investigation | Separate party identity from a reusable character name | — |
| [PARTY-17](https://github.com/TheEvilLarry/ExileX2/blob/tracker/PARTY.md#party-17) | P2 | Implementation | Retire pending offers when the invited player's last session closes | PARTY-11 |

### [Conquerors league](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md)

| Task | Priority | Type | Goal | Requires |
|---|---|---|---|---|
| [LEAGUE-01](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-01) | P1 | Investigation | Name the fields of the Conquerors mission tables | — |
| [LEAGUE-02](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-02) | P1 | Investigation | List what a Conquerors supply site contains | — |
| [LEAGUE-03](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-03) | P1 | Implementation | Guard one Act 1 supply camp and lock its chest | LEAGUE-02 |
| [LEAGUE-04](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-04) | P2 | Investigation | Trace the prisoners at Clearfell’s bridge | — |
| [LEAGUE-05](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-05) | P1 | Investigation | Generate one Conquerors battlefield offline | — |
| [LEAGUE-06](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-06) | P1 | Investigation | Decode the message behind the Conquerors mission list | LEAGUE-01 |
| [LEAGUE-07](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-07) | P2 | Implementation | Link Sigbert and Godwin when one of them dies | — |
| [LEAGUE-08](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-08) | P1 | Regression | Unlock both chests of one camp without freeing another camp | — |
| [LEAGUE-09](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-09) | P1 | Regression | Leave room for ordinary guards when the rare spawn radius is full | — |
| [LEAGUE-10](https://github.com/TheEvilLarry/ExileX2/blob/tracker/LEAGUE.md#league-10) | P1 | Regression | Keep camp numbers aligned after a missing pack table entry | — |

## Open points from the 0.5.5 work

These have no tracker entry yet. [Status](Status.md) describes what is already there.

- **Map encounters:** ritual altars and abysses. The server has the altars of Freythorn ([notes](docs/poe2-act1-bosses.md#the-ritual-altars-of-freythorn)), no code for those of maps and the Hunting Grounds, nor for abysses, only skills, monsters, items and
  the Well of Souls of those names ([what the client holds of an abyss](docs/poe2-crafting-systems.md)). Their packs come one after
  another, as a strongbox's do: from a tester, who knows the official game.
- **Recorded areas of Act 1** (official server, 27 and 28 December 2026, 1.0.1): the Riverbank had 27 monsters in packs where its table says 60; which
  group of guards a strongbox takes (three of three took the first); the assassin's scene in G1_8 with its two rewards; the names of the vendors' tabs and
  the price of a gamble; what falls above level 13.
- **Gems:** meta gems and their energy, combos and seals, granted buffs (Ice Bite, Innervate, Arcane Surge), reservation
  efficiency ([gem mechanics](docs/poe2-gem-mechanics.md)).
- **Supports in 1.0:** the renamed chain penalty, Brutality, surpassing charge chances and the 99 new supports.
- **Offence:** a roll per damage type, added damage effectiveness, armour against elemental damage
  ([formulas](docs/poe2-offence-calc.md), "Not done").
- **Passives:** the keystones and ascendancy mechanics listed as open in the [passive tree](docs/poe2-passive-tree.md),
  and the keystones 1.0 added (Arcane Archery, Embrace the Night, Emergency Aid, Indomitable Will, Trarthan Ingenuity,
  Withering Disintegration).
- **Crafting:** the Orb of Chance's odds, the open rows of the [crafting systems](docs/poe2-crafting-systems.md), the item fields for sanctified
  and foreseeing items ([crafting](docs/poe2-items-crafting.md), "Open").
- **Boss movement:** TableCharge, MinotaurBurrow, the clips' MoveEvents, Geonor's wolf shapeshift
  ([boss notes](docs/poe2-boss-fights-web.md), "Still open").
- **Monster weapons:** the crossbow layout, `.ot` `main_hand_unarmed_type`, and bow monsters without a skill kit.
- **Quests:** the Red Vale's "seen" flags, rewards that no NPC offers, the summon-ally points and the permanent-reward
  shrines ([Acts 3 and 4](docs/poe2-quests-act3-4.md)).
