# First trial altar (BUILD-05)

Steam build 27643583 (24 December 2026) and 1.0.1 build 27775983 (`PathOfExileSteam.exe`). Local data and 1.0.1 client disassembly verify the first trial altar, the `OpenUi` (`0x98`) selector arguments, the confirm wire messages (`0x45` / `0x46`), and client-local cancellation.

## What the saved flags mean

| Observation | Server consequence |
| --- | --- |
| Ascent to Power state 215 requires `G2_2SaltGolemBossKilled` without `HaveAscendancy`. | The character may choose a first class. |
| State 214 has the kill and class flags but lacks `AscendancyDevice1Used`. | Choosing a class and collecting passive points are distinct steps. `AscendancyDevice.ot` switches `label_description` on `HaveAscendancy`. |
| States 212 and 213 include `AscendancyDevice1Used`. `SanctumAscendancyDeviceFloor1.ot` sets `activated`, hides its minimap icon, and disables targeting on that flag. | A repeat use must never award more points. |
| Balbala and Trialmaster dialogue uses `SendOpenScreen(AscendancyClassSelectorWindow, 2)` and requires both `HaveAscendancy` and `CanRespecAscendancy`. | A test class saved without the earned flag cannot be exchanged for another class through the paid choice handler. |

## 1.0.1 selector protocol (`PathOfExileSteam.exe`, build 27775983)

- **Opening (`S→C 0x98`, 1.0.1 wire `0xa4`, dispatcher `0x14250ad10`, jump table `0x14250c6ec[0x08]` → `0x14250b1ee` → `0x141160120` → `AscendancyClassSelectorWindow::Show` `0x140eaf640`):**
  - `OpenUi(kind = 0x08, a, b, 0, 0)` (see `InstancePassivesPoe2.OpenAscendancySelector`):
    - `a` (`u32`, `0..2`, values `>= 3` clamped to `0` at `0x140eaf701`) selects the title-banner texture loaded in constructor `0x140eaf175`–`0x140eaf19f`:
      - `0` = `Art/2DArt/UIImages/InGame/Ascendancy/AscendancyTitleKarui`
      - `1` = `Art/2DArt/UIImages/InGame/Ascendancy/AscendancyTitleMaraketh` (**Trial of the Sekhemas**, `SanctumAscendancyDeviceFloor1`)
      - `2` = `Art/2DArt/UIImages/InGame/Ascendancy/AscendancyTitleVaal` (**Trial of Chaos** / Balbala & Trialmaster dialogue)
    - `b` (`u32`, tested `!= 0` at `0x14250b1f5`) is `isVariant` (`0` = normal `FourAscendancyAppear`, `!= 0` = `AbyssalLichAppear`).
  - **First choice vs paid change is not controlled by `a`:** `0x14250b20c` reads the player's current class byte (`[player + 0x158]`), and `Show` (`0x140eaf79e`–`0x140eaf7c5`) branches on `(classByte >> 5) != 0`.
- **Confirm (`0x140eb0330`):**
  - When the character has no ascendancy yet, or when choosing a variant (`b != 0` or `BaseAscendancy` at `[row + 0x5d] != 0`), the client calls `0x14250c9d0` and sends **C→S wire `0x45`** (code `0x40`, `FirstAscendancyChoice`).
  - When changing an existing ascendancy (`(classByte >> 5) != 0` and `BaseAscendancy == 0`), the window displays the `<<village_gold>>` refund price and sends **C→S wire `0x46`** (code `0x41`, `AscendancyChoice`) at `0x140eb04a5`.
- **Cancel / Close (`0x140eb01b0`):**
  - Purely client-local hide (`0x142bf99a0` + `0x140eb1480`); **no wire message is sent**. The only network senders in `AscendancyClassSelectorWindow` (`0x140ead0c0`–`0x140eb18a9`) are `0x45` and `0x46` in Confirm, and kind `0x08` is absent from the `CloseUi` (`0x3a0` / code `0x36e`) static panel table at `0x1435a7da0`.
  - On the server, leaving the altar's reach, dying, reloading, or issuing `/trial cancel` expires `_trialChoicePending` while preserving all saved floor-completion flags so clicking the altar again re-opens the selector.

[PassiveRulesPoe2TestsAscendancy](../../tests/GameServer.Core.Tests/PassiveRulesPoe2TestsAscendancy.cs) covers both flags, a reload, class restrictions, repeat choices, nodes, gold, and the end-to-end `SanctumAscendancyDeviceFloor1` altar flow (incomplete trial refusal, Geode no-credit, verified Maraketh `OpenUi(0x08, 1, 0)`, client-local cancel preserving trial progress, native `0x45` selection without chat, reload, point claim, and repeat no-op). [SekhemasRouteTests](../../tests/GameServer.Core.Tests/SekhemasRouteTests.cs) covers the route switches and altar gating.

## Check choices across classes

[PassiveRulesPoe2TestsAscendancyMatrix](../../tests/GameServer.Core.Tests/PassiveRulesPoe2TestsAscendancyMatrix.cs) runs on a small synthetic tree in the offline suite. To include a [matching private stage](poe2-1.0.md#generate-a-private-trial-dataset), set `Game_POE2_BUILD` and `LE2_STAGE` in the test shell, then run from the repository root.

```powershell
dotnet test tests/GameServer.Core.Tests -c Release --filter FullyQualifiedName~PassiveRulesPoe2TestsAscendancyMatrix
```

Cases with `staged: True` use the generated tree, passive nodes and refund prices. The test pairs each enabled, non-placeholder first choice with every character row and tries each direction of a change within a class. It follows free nodes to spend one point, checks the exact refund cost and repeats the change. A fresh session reads back the saved nodes, flags and gold after both accepted and refused requests.

## Live check note

The Gateway's `Game_POE2_TRIAL_NATIVE_SELECTOR=1` opt-in (with `Game_POE2_OPEN_SCREENS=1` on the [local trial routes](poe2-trials-local.md)) now sends `OpenUi(0x08, 1, 0)` (Maraketh theme). Keep it opt-in until the full in-client playthrough ([QUEST-36](https://github.com/TheEvilLarry/ExileX2/blob/tracker/QUEST.md#quest-36)) verifies the altar visuals, selection, reward claim, and re-entry live.
