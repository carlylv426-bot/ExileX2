using System.Buffers.Binary;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

// The parts of the Rust King's attacks as the official server sent them, 28 Dec, 1.0.1 (RustKingEffectsPoe2; each needs Game_POE2_RUST_KING_EFFECTS, on by default).
public partial class BossesRecordedPoe2Tests
{
    // One part of his: when, which skill of his list (from 1), by an event (0x1fa) or not, its flags, its cell, its target object, its start.
    sealed record Part(double At, int Skill, bool ByEvent, int Flags, (int X, int Y) Cell, (int X, int Y) Him, uint Target, (int X, int Y) Start, string Hex);

    static Part? PartOf(InstanceSessionPoe2? fight, double t, byte[] m)
    {
        ushort id = BinaryPrimitives.ReadUInt16BigEndian(m);
        if (fight is null || id is not (InstanceSkillsPoe2.TriggeredActionId or InstanceSkillsPoe2.TriggeredAtEventId)
            || BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) != fight.MonsterId(0)) return null;
        (int, int) Cell(int from) => (BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(from)) & 0x3fff, BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(from + 2)) & 0x3fff);
        int flags = BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(19));
        bool aimed = (flags & 0x2020) == 0x2020;
        return new(t, (int)(BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(13)) - ActorSkillsPoe2.FirstSkillId) + 1, id == InstanceSkillsPoe2.TriggeredAtEventId, flags, Cell(m.Length - 4),
            fight.MonsterCell(0, t), aimed ? BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(25)) : 0, aimed ? Cell(29) : default, Convert.ToHexString(m));
    }

    static (Seen Seen, List<Part> Parts, InstanceSessionPoe2 Fight)? PartsOf(string effect, double seconds, int cells, int phase = 0)
    {
        var move = Act1BossScripts.RustKingScript.Phases[phase].Moves.First(m => m.Effect == effect) with { OncePerPhase = false, CooldownSeconds = 100 };
        var script = Act1BossScripts.RustKingScript with { Rest = _ => 0, Phases = [new BossPhasePoe2("one") { Moves = [move] }] };
        List<Part> parts = [];
        InstanceSessionPoe2? fight = null;
        return Fight(Act1BossScripts.RustKing, script, seconds, cells, 1, look: (s, _, _) => fight = s, message: (t, m) => { if (PartOf(fight, t, m) is { } p) parts.Add(p); }) is { } seen
            ? (seen, parts, fight!) : null;
    }

    [Fact]
    public void The_Rust_Kings_cascade_sends_its_claws_and_its_blow()
    {
        if (PartsOf("RustKingClawCascadeEAA", 12, 28) is not var (seen, parts, _)) return;
        var a = Assert.Single(seen.Acts, x => x.Skill == "RustKingClawCascadeEAA");
        string all = string.Join("\n", parts.Select(p => $"{p.At - a.At:0.000} {p.Skill} {p.Cell} of {p.Him} {p.Hex}"));
        // 14 and 15 the rows, 20 and 21 their claws, 5 the blow.
        Assert.True(parts.Count == 17, all);
        foreach (var (row, claw, at, ahead, wide) in new[] { (14, 20, 0.353, 45, 35), (15, 21, 0.449, 70, 45) })
        {
            var told = Assert.Single(parts, p => p.Skill == row);
            Assert.True(told.ByEvent && told.Flags == 0x281 && told.Cell == told.Him && Math.Abs(told.At - a.At - at) < 0.05, all);
            var claws = parts.Where(p => p.Skill == claw).ToList();
            Assert.True(claws.Count == 7, all);
            for (int n = 0; n < 7; n++)
            {
                var p = claws[n];
                Assert.True(!p.ByEvent && p.Flags == 0x281 && Math.Abs(p.At - told.At - n * 0.0714) < 0.025, all);
                // She stands west of him: ahead is −x. The strip is 30 long in seven steps, and the row strews each claw by up to the root of 5 cells.
                Assert.True(Math.Abs(p.Him.X - p.Cell.X - (ahead + n * 30 / 7.0)) < 4 && Math.Abs(p.Cell.Y - p.Him.Y) <= wide / 2.0 + 4, all);
            }
            Assert.True(claws.Max(p => p.Cell.Y) - claws.Min(p => p.Cell.Y) > 8, all);
        }
        var blow = Assert.Single(parts, p => p.Skill == 5);
        Assert.True(blow.ByEvent && blow.Cell == blow.Him && Math.Abs(blow.At - a.At - 1.605) < 0.05, all);
        // As recorded from the clip's number on: 1.605 s, the event's name and its place.
        Assert.Contains("000000023FCD79", blow.Hex, StringComparison.Ordinal);
        Assert.Contains("9D2BBF877C", blow.Hex, StringComparison.Ordinal);
    }

    [Fact]
    public void The_Rust_King_raises_each_soldier_with_a_part_and_a_beam()
    {
        if (!RustKingRecordedPoe2.Enabled || PartsOf("RustKingBossSummonSkeletonsGT", 8, 20, phase: 1) is not var (seen, parts, fight)) return;
        var a = Assert.Single(seen.Acts, x => x.Skill == "RustKingBossSummonSkeletonsGT");
        string all = string.Join("\n", parts.Select(p => $"{p.At - a.At:0.000} {p.Skill} {p.Cell} of {p.Him} {p.Hex}"));
        var raised = parts.Where(p => p.Skill == 7).ToList();
        var beams = parts.Where(p => p.Skill == 28).ToList();
        Assert.True(raised.Count == 17 && beams.Count == 17 && parts.Count == 34, all);
        Assert.True(raised.All(p => p.Flags == 0x281 && Apart(p.Cell, p.Him) is > 53 and < 62), all);
        Assert.True(raised[0].At - a.At is > 0.66 and < 0.74 && raised[16].At - a.At is > 2.3 and < 2.42, all);
        Assert.True(beams.All(p => p.Flags == 0x22a1), all);
        // Each to a soldier of its own, a tick after its part, all from one place on him, 7.3 cells off.
        Assert.Equal(17, beams.Select(p => p.Target).Distinct().Count());
        foreach (var (part, beam) in raised.Zip(beams)) Assert.True(beam.At - part.At is > 0.015 and < 0.06 && Apart(part.Cell, beam.Cell) < 6, all);
        Assert.Single(beams.Select(p => p.Start).Distinct());
        Assert.InRange(Apart(beams[0].Start, beams[0].Him), 6, 8.5);
        Assert.True(Enumerable.Range(1, 60).Count(k => beams.Any(p => p.Target == fight.MonsterId(k))) == 17, all);
    }
}
