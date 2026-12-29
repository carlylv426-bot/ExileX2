namespace GameServer.Data.Terrain.Generation;

/// <summary>
/// Conquerors mission, enemy troop, and unit table layouts on Steam build 27643583 (LEAGUE-01,
/// Agents/docs/poe2-conquerors-tables.md). Validates exact row sizes and decodes verified columns and references.
/// </summary>
public static class Poe2ConquerorsData
{
    public const int MissionsRowSize = 238;
    public const int MissionEnemyTroopsRowSize = 38;
    public const int TroopTypesRowSize = 310;
    public const int UnitTypesRowSize = 67;
    public const int PvPMissionsRowSize = 32;

    public sealed record Mission(string Id, string Name, int? WorldArea, int? QuestFlag1, int? QuestFlag2, int? Quest);
    public sealed record EnemyTroop(int? Mission, int? TroopType);
    public sealed record TroopType(string Name, int? UnitType1);
    public sealed record UnitType(int? MonsterVariety);

    public static IReadOnlyList<Mission> ReadMissions(byte[] data)
    {
        var dat = new RawDat(data);
        if (dat.RowSize != MissionsRowSize)
            throw new InvalidDataException($"ConquerorsMissions row size {dat.RowSize} != {MissionsRowSize}");
        var list = new List<Mission>(dat.Count);
        for (int i = 0; i < dat.Count; i++)
            list.Add(new(dat.String(i, 0x000), dat.String(i, 0x018),
                dat.Ref(i, 0x031), dat.Ref(i, 0x059), dat.Ref(i, 0x069), dat.Ref(i, 0x089)));
        return list;
    }

    public static IReadOnlyList<EnemyTroop> ReadEnemyTroops(byte[] data)
    {
        var dat = new RawDat(data);
        if (dat.RowSize != MissionEnemyTroopsRowSize)
            throw new InvalidDataException($"ConquerorsMissionEnemyTroops row size {dat.RowSize} != {MissionEnemyTroopsRowSize}");
        var list = new List<EnemyTroop>(dat.Count);
        for (int i = 0; i < dat.Count; i++)
            list.Add(new(dat.Ref(i, 0x000), dat.Ref(i, 0x012)));
        return list;
    }

    public static IReadOnlyList<TroopType> ReadTroopTypes(byte[] data)
    {
        var dat = new RawDat(data);
        if (dat.RowSize != TroopTypesRowSize)
            throw new InvalidDataException($"ConquerorsTroopTypes row size {dat.RowSize} != {TroopTypesRowSize}");
        var list = new List<TroopType>(dat.Count);
        for (int i = 0; i < dat.Count; i++)
            list.Add(new(dat.String(i, 0x01d), dat.Ref(i, 0x03d)));
        return list;
    }

    public static IReadOnlyList<UnitType> ReadUnitTypes(byte[] data)
    {
        var dat = new RawDat(data);
        if (dat.RowSize != UnitTypesRowSize)
            throw new InvalidDataException($"ConquerorsUnitTypes row size {dat.RowSize} != {UnitTypesRowSize}");
        var list = new List<UnitType>(dat.Count);
        for (int i = 0; i < dat.Count; i++)
            list.Add(new(dat.Ref(i, 0x008)));
        return list;
    }
}
