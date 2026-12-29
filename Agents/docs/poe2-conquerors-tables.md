# PoE2 Conquerors mission, troop, and battlefield tables (`LEAGUE-01`)

Decoded from Steam build `27643583` (`1.0.1`) via `scripts/re/poe2/dat.py` against `data/schema/schema.min.json`. Every foreign-row reference across all five tables was verified to point to an existing row of its target table (**1,932 references checked, 0 out-of-range**). Unknown columns are left unnamed.

## Table layouts and row sizes (build `27643583`)

### `ConquerorsMissions.datc64` — 53 rows, 238 bytes (`0xee`) per row (410 refs verified, 0 bad)

| Offset | Size | Column | Type | Target table |
|---|---|---|---|---|
| `+0x000` | 8 B | `Id` | `string` | — |
| `+0x018` | 8 B | `Name` | `string` | — |
| `+0x020` | 8 B | `Description` | `string` | — |
| `+0x031` | 16 B | `WorldArea` | `foreignrow` | `WorldAreas` (battlefield area) |
| `+0x059` | 16 B | `QuestFlag1` | `foreignrow` | `QuestFlags` (mission revealed) |
| `+0x069` | 16 B | `QuestFlag2` | `foreignrow` | `QuestFlags` (mission complete) |
| `+0x089` | 16 B | `Quest` | `foreignrow` | `Quest` |
| `+0x099` | 16 B | `ConquerorsTroopType` | `foreignrow` | `ConquerorsTroopTypes` |
| `+0x0a9` | 16 B | `ConquerorsTroopTypes1` | `foreignrow[]` | `ConquerorsTroopTypes` |
| `+0x0b9` | 16 B | `ConquerorsTroopTypes2` | `foreignrow[]` | `ConquerorsTroopTypes` |
| `+0x0da` | 16 B | `NPCTextAudio` | `foreignrow` | `NPCTextAudio` |

### `ConquerorsMissionEnemyTroops.datc64` — 143 rows, 38 bytes (`0x26`) per row (286 refs verified, 0 bad)

| Offset | Size | Column | Type | Target table |
|---|---|---|---|---|
| `+0x000` | 16 B | `ConquerorsMission` | `foreignrow` | `ConquerorsMissions` |
| `+0x012` | 16 B | `ConquerorsTroopType` | `foreignrow` | `ConquerorsTroopTypes` |

### `ConquerorsTroopTypes.datc64` — 137 rows, 310 bytes (`0x136`) per row (1,093 refs verified, 0 bad)

| Offset | Size | Column | Type | Target table |
|---|---|---|---|---|
| `+0x01d` | 8 B | `Name` | `string` | — |
| `+0x025` | 8 B | *(self-ref)* | `row` | `ConquerorsTroopTypes` |
| `+0x03d` | 16 B | `ConquerorsUnitType1` | `foreignrow` | `ConquerorsUnitTypes` |
| `+0x051` | 16 B | `ConquerorsUnitTypes` | `foreignrow[]` | `ConquerorsUnitTypes` |
| `+0x071` | 16 B | `ConquerorsUnitType2` | `foreignrow` | `ConquerorsUnitTypes` |
| `+0x081` | 16 B | `ConquerorsUnitType3` | `foreignrow` | `ConquerorsUnitTypes` |
| `+0x0b5` | 8 B | `Description` | `string` | — |
| `+0x0bd` | 16 B | `NPCTextAudio1` | `foreignrow` | `NPCTextAudio` |
| `+0x0cd` | 16 B | `NPCTextAudio2` | `foreignrow` | `NPCTextAudio` |
| `+0x0dd` | 16 B | `ConquerorsTroopTags` | `foreignrow[]` | `ConquerorsTroopTags` |
| `+0x101` | 16 B | `ConquerorsTroopResistances` | `foreignrow[]` | `ConquerorsTroopResistances` |
| `+0x115` | 16 B | `Stats1` | `foreignrow[]` | `Stats` |
| `+0x125` | 16 B | `Stats2` | `foreignrow[]` | `Stats` |

### `ConquerorsUnitTypes.datc64` — 137 rows, 67 bytes (`0x43`) per row (137 refs verified, 0 bad)

| Offset | Size | Column | Type | Target table |
|---|---|---|---|---|
| `+0x008` | 16 B | `MonsterVariety` | `foreignrow` | `MonsterVarieties` |

### `ConquerorsPvPMissions.datc64` — 3 rows, 32 bytes (`0x20`) per row (6 refs verified, 0 bad)

| Offset | Size | Column | Type | Target table |
|---|---|---|---|---|
| `+0x000` | 16 B | `ConquerorsFaction` | `foreignrow` | `ConquerorsFactions` |
| `+0x010` | 16 B | `ConquerorsMission` | `foreignrow` | `ConquerorsMissions` |

## Worked mission example (`ConquerorsMissions[0]`)

- **Id**: `Conquerors_G1Q1_ForestOutpost` ("Forest Outpost")
- **Battlefield (`WorldArea`)**: `WorldAreas[507]` → `Conquerors_ForestCamp` ("Forest Outpost")
- **Quest & flags**: `Quest` = `ConquerorsAct1a`, `QuestFlag1` = `ConquerorsG1Mission1Revealed`, `QuestFlag2` = `ConquerorsG1Mission1Complete` (reward/progression flags)
- **Enemy troops (`ConquerorsMissionEnemyTroops` where `ConquerorsMission == 0`)**:
  1. `ConquerorsTroopTypes[56]` (`Ezomyte Soldier`) → `ConquerorsUnitTypes[34]` → `Metadata/Monsters/Conquerors/Ezomyte/CourtGuards/CourtGuardConquerors`
  2. `ConquerorsTroopTypes[58]` (`Ezomyte Sharpshooter`) → `ConquerorsUnitTypes[37]` → `Metadata/Monsters/Conquerors/Ezomyte/CourtGuardArcherConquerors`
  3. `ConquerorsTroopTypes[56]` (`Ezomyte Soldier`) → `ConquerorsUnitTypes[34]` → `Metadata/Monsters/Conquerors/Ezomyte/CourtGuards/CourtGuardConquerors`

Row sizes and reference decoding are checked in `Poe2ConquerorsData` (`src/GameServer.Data/Terrain/Generation/Poe2ConquerorsData.cs`) and `Poe2EndgameDataTests.Conquerors_mission_and_troop_tables_verify_row_sizes_and_decode_mission_references`.
