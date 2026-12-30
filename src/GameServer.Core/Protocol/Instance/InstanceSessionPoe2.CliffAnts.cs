using GameServer.Core.World;

namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// A Boulder Ant that a wall spawner of the Halani Gates' cliffs lets out (<see cref="Poe2RoomSpawners.RockSliderSpawner"/>; env <c>Game_POE2_CLIFF_ANTS</c>). Recorded on the official
/// server (29 Dec 2026, 1.0.1, six of them): its object did not exist before. It is created on the wall's cell in its own stance, hidden_monster on it, with the action that brings it out not
/// begun yet (<see cref="ActingPoe2.Begins"/>): Emerge with a boulder, Emerge2 without one, no_rocks and the loss's buff there already. Its clip carries it 14 to 17 cells out of the rock in
/// 0.3 s. As it ends the ant is ordered into its stance, ChangeToStance1 at her or ChangeToStance3 at itself, and 1.0 s later it is told the stance, loses the buff and can be hurt.
/// <para>With or without a boulder is an even draw (the script of its row in the client's TableMonsterSpawners; recorded three and three). When a spawner lets its ant out is inferred: the
/// farthest was made at 48.5 cells from her, and one was still in its wall with her at 52.</para>
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    // Its clips' lengths as the orders followed them, and that of the change of stance.
    private const double ClimbsWithBoulder = 2.0, ClimbsWithout = 1.77, CliffStanceSeconds = 1.0;
    private const int LandsAtLeast = 14, LandsAtMost = 17;

    private bool ComesOutOfACliff(int i) => _monsters[i] is { ComesAfter: not null, VarietyId: Poe2RoomSpawners.RockSlider };

    private List<byte[]> ClimbsOut(int i, double now)
    {
        uint id = MonsterId(i);
        var s = _monsterStates[i];
        bool boulder = _random.Next(2) == 0;
        var own = CurrentObject(i);
        (int X, int Y) wall = (own.GridX, own.GridY);
        var (land, rotation) = LandsBelow(wall, own.Rotation);
        own = own with { Rotation = rotation };
        if (!boulder)
        {
            own = own.WithState(RocksLost, 1);
            _boulderGone.Add(i);
        }
        var hidden = Buffs.Find("hidden_monster");
        // (The record's position is the wall's; where the server has it is where the clip puts it down.)
        _addObjects[i] = own;
        s.Walk.Place(StandingCell(i, land, now), now);
        land = MonsterCell(i, now);
        TurnsTo(i, land.X - wall.X, land.Y - wall.Y);
        _onBalconies.Add(i);
        var acting = new ActingPoe2(BossBasicActionsPoe2.SkillId(boulder ? "Emerge" : "Emerge2")!.Value, NextActionSequence(id), id, wall.X, wall.Y, ActingPoe2.BeginsFlags, 0) { Begins = true };
        List<byte[]> sent = [.. MonsterCreated(i, own with
        {
            ExtraStats = [.. own.ExtraStats, .. HiddenStats.Select(k => (k, 1))], Buffs = hidden is null ? [] : [(HelperHiddenNumber, hidden)], Acting = acting,
        })];
        if (!boulder) sent.AddRange(ApplyBuff(id, BoulderBuff, double.PositiveInfinity, now, sourceId: id));
        double outAt = now + (boulder ? ClimbsWithBoulder : ClimbsWithout);
        s.Aggro = true;
        s.FreeAt = s.NextDecision = outAt + CliffStanceSeconds;
        Schedule(outAt, t => _monsterLife[i] <= 0 || !_onBalconies.Contains(i) ? []
            : [.. ToldAsRecorded(i, land, boulder ? Walk.Cell(t) : land, BossBasicActionsPoe2.SkillId(boulder ? "ChangeToStance1" : "ChangeToStance3")!.Value, boulder ? PlayerId : id, NextOrderNumber(id))]);
        Schedule(outAt + CliffStanceSeconds, t =>
        {
            if (_monsterLife[i] <= 0 || !_onBalconies.Remove(i)) return [];
            List<byte[]> free = TellStance(i, boulder ? 1 : WithoutBoulderStance);
            if (hidden is not null) free.Add(InstanceBuffsPoe2.RemoveBuff(id, HelperHiddenNumber));
            free.Add(InstanceCombatPoe2.StatsUpdate(id, [.. HiddenStats.Select(k => (k, 0))]));
            return free;
        });
        return sent;
    }

    // The nearest floor 14 to 17 cells off, straight out of the wall. Recorded: against the way its rotation stands for elsewhere (1.57: 14 to 17 cells to -x, 4.71: to +x), its clip
    // brings it out backwards. (Ours: where the level has no floor there, the first other side that has.)
    private ((int X, int Y) Cell, float Rotation) LandsBelow((int X, int Y) wall, float rotation)
    {
        foreach (double turn in (double[])[0, Math.PI, Math.PI / 2, -Math.PI / 2])
            for (int cells = LandsAtLeast; cells <= LandsAtMost; cells++)
                if (At(turn, cells) is var there && WalkableCell(there.X, there.Y)) return (there, (float)(rotation + turn));
        return (At(0, LandsAtLeast), rotation);

        (int X, int Y) At(double turn, int cells) =>
            (wall.X + (int)Math.Round(cells * Math.Cos(rotation + turn + Math.PI / 2)), wall.Y + (int)Math.Round(cells * Math.Sin(rotation + turn + Math.PI / 2)));
    }
}
