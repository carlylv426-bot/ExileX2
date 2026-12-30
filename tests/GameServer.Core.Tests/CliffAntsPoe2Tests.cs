using System.Buffers.Binary;
using GameServer.Core.Accounts;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;

namespace GameServer.Core.Tests;

/// <summary>The Boulder Ants that come out of the cliffs of the Halani Gates (Game_POE2_CLIFF_ANTS), as six did on the official server (recording 20261229-201458).</summary>
public class CliffAntsPoe2Tests
{
    static readonly string[] States = ["no_rocks", "no_collision"], Components = [.. MonsterObjectPoe2.BaseComponents, "StateMachine"];
    static readonly Poe2Buffs.Buff Hidden = new("hidden_monster", 152, true, 0, 0, false, []), NoBoulder = new("rock_slider_resistances_loss", 2324, true, 0, 0, false, []);
    static readonly byte[] BeginEmerge = Bytes(0x20004101), BeginEmerge2 = Bytes(0x2000239b);
    const float OutToTheLeft = (float)(Math.PI / 2);

    static byte[] Bytes(uint little) { var b = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(b, little); return b; }

    static Poe2Monster[] InTheWall(int x) =>
        [.. Poe2RoomSpawners.Waiting(Poe2RoomSpawners.In([new(Poe2RoomSpawners.RockSliderSpawner, null, null, x, 200, OutToTheLeft)]),
            Poe2RoomSpawners.In([new(Poe2RoomSpawners.RockSliderSpawner, null, null, x, 200, OutToTheLeft)]).Select(s => new Poe2Monster(s.Monster.Type, 795, 20,
                new MonsterObjectPoe2(s.Monster.X, s.Monster.Y, 100, Components, s.Monster.Rotation, SharedStates: States),
                new Poe2Monsters.Variety(s.Monster.Type, 795, Components, States, AttackSpeed: 1000, MaximumAttackDistance: 4, MovementSpeed: 7, MaxAgroRange: 60), null,
                new Poe2Monsters.Attack(5, 5, 1000, 4, 21391, 26777))))];

    static InstanceSessionPoe2 Enter(int x, int seed)
    {
        var s = new InstanceSessionPoe2(new PlayerObjectPoe2(GridX: 200, GridY: 200, Life: 5_000_000, Skills: Poe2StartingSkills.For(Poe2Classes.Of(CharacterClass.Warrior))),
            monsters: InTheWall(x), random: new Random(seed)) { Buffs = new Poe2Buffs([Hidden, NoBoulder]), RocksByTheRoll = true, LostRocksShown = true };
        var entered = s.Handle(Convert.FromHexString("009A003533F5D53A64F181"), -InstanceSessionPoe2.ArrivalSeconds).ToList();
        Assert.DoesNotContain(entered, m => Creates(s, m));
        return s;
    }

    static bool Creates(InstanceSessionPoe2 s, byte[] m) =>
        BinaryPrimitives.ReadUInt16BigEndian(m) == InstanceProtocolPoe2.CreateObjectId && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == s.MonsterId(0);

    // The skill the ant is ordered to.
    static uint? Order(InstanceSessionPoe2 s, byte[] m) => m.Length >= 17 && BinaryPrimitives.ReadUInt16BigEndian(m) == InstanceSkillsPoe2.ActionStartedId
        && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(2)) == s.MonsterId(0) ? BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(m.Length - 7)) : null;

    [Fact]
    public void It_comes_out_with_or_without_its_boulder_and_can_be_hurt_only_when_it_stands()
    {
        var kinds = new List<bool>();
        for (int seed = 1; seed <= 12; seed++)
        {
            var s = Enter(245, seed);
            var sent = new List<(double At, byte[] M)>();
            int lifeInside = -1;
            for (double t = 0; t < 5; t += 0.01)
            {
                sent.AddRange(s.Tick(t).Select(m => (t, m)));
                if (lifeInside < 0 && sent.Count(x => Creates(s, x.M)) == 1 && t > sent.First(x => Creates(s, x.M)).At + 2.5)
                {
                    _ = s.DamageMonsterQuietly(0, 10, t).ToList();
                    lifeInside = s.MonsterLife(0);
                }
            }

            var made = Assert.Single(sent, x => Creates(s, x.M));
            Assert.InRange(made.At, 0, 1);
            bool boulder = made.M.AsSpan().IndexOf(BeginEmerge) >= 0;
            kinds.Add(boulder);
            Assert.Equal(!boulder, made.M.AsSpan().IndexOf(BeginEmerge2) >= 0);
            Assert.Equal(boulder ? 0 : 1, s.CurrentObject(0).State("no_rocks"));
            bool lossTold = sent.Any(x => x.At == made.At && Enumerable.Range(0, 20).Any(n => x.M.SequenceEqual(InstanceBuffsPoe2.AddBuff(s.MonsterId(0), (ushort)n, 2324, s.MonsterId(0), 0, values: []))));
            Assert.Equal(!boulder, lossTold);

            var order = sent.First(x => Order(s, x.M) is not null);
            Assert.Equal(boulder ? 0x200016c7u : 0x200016c5u, Order(s, order.M));
            Assert.InRange(order.At - made.At, (boulder ? 2.0 : 1.77) - 1e-6, (boulder ? 2.0 : 1.77) + 0.035);
            var stands = sent.First(x => x.M.SequenceEqual(InstanceSkillsPoe2.SetStance(s.MonsterId(0), boulder ? 1 : 3)));
            Assert.InRange(stands.At - order.At, 0.965, 1.035);
            Assert.Contains(sent, x => x.At == stands.At && x.M.SequenceEqual(InstanceBuffsPoe2.RemoveBuff(s.MonsterId(0), 2)));
            Assert.Equal(100, lifeInside);
            // In front of the wall from the start, on its left.
            Assert.InRange(s.MonsterCell(0, made.At).X, 200, 231);
            _ = s.DamageMonsterQuietly(0, 10, 5).ToList();
            Assert.Equal(90, s.MonsterLife(0));
        }
        Assert.Contains(true, kinds);
        Assert.Contains(false, kinds);
    }

    // The farthest was made at 48.5 cells; one stayed in with her at 52.
    [Theory]
    [InlineData(49, true)]
    [InlineData(52, false)]
    public void It_stays_in_its_wall_until_she_is_near(int cells, bool comes)
    {
        var s = Enter(200 + cells, 1);
        var sent = new List<byte[]>();
        for (double t = 0; t < 3; t += 0.05) sent.AddRange(s.Tick(t));
        Assert.Equal(comes ? 1 : 0, sent.Count(m => Creates(s, m)));
        Assert.Equal(!comes, s.IsWaitingToEmerge(0));
    }

    [Fact]
    public void The_voltaxic_spawner_was_not_recorded_and_brings_none() =>
        Assert.Empty(Poe2RoomSpawners.In([new("Metadata/Monsters/RockSlider/VoltaxicSlider/RockSlider_WallSpawner", null, null, 1, 1, 0)]));

    // The recorded record of ant 1696 from its skill on, with the stamp the server does not know at its constructor's value.
    [Fact]
    public void An_action_that_has_not_begun_is_written_as_recorded()
    {
        var w = new BlobWriter();
        new ActingPoe2(0x20004101, 0x86a1, 0x6a0, 0x3c7, 0x839, ActingPoe2.BeginsFlags, 0) { Begins = true }.Write(w, 1);
        Assert.Equal("01410020a186ffffffffa0060000c70300003908000000080000000000000000000000000100000000000000", Convert.ToHexStringLower(w.ToArray()));
    }
}
