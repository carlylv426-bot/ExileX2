using GameServer.Core.Protocol.Instance;
using GameServer.Core.Protocol.Login;

namespace GameServer.Core.Tests;

/// <summary>PoE2 direction movement, C→S 0x63 and S→C 0x64 (PORTING-POE2.md, wave 12).</summary>
public class InstanceMovementPoe2Tests
{
    [Theory]
    // Captured live 2026-11-03 (lockstep, so the cell is 0, 0): clicks down-right, up-left, straight up, then release.
    [InlineData("006300807F807F000000", 127, 127)]
    [InlineData("006300BF81BF81000000", -127, -127)]
    [InlineData("00630000BF4C000000", 0, -180)]
    [InlineData("0063000000000000", 0, 0)]
    public void Direction_move_is_the_slot_four_compact_ints_and_a_flag(string hex, int dx, int dy)
    {
        byte[] wire = Convert.FromHexString(hex);

        var move = InstanceMovementPoe2.ReadDirectionMove(wire, out int length);

        Assert.Equal(new InstanceMovementPoe2.DirectionMove(0, dx, dy, 0, 0, 0), move);
        Assert.Equal(wire.Length, length);
        Assert.Equal(dx == 0 && dy == 0, move!.IsStop);
    }

    [Fact]
    public void Direction_move_needs_its_id_and_every_field()
    {
        byte[] wire = Convert.FromHexString("006300807F807F000000");

        Assert.Null(InstanceMovementPoe2.ReadDirectionMove(wire.AsSpan(0, 9), out _));
        Assert.Null(InstanceMovementPoe2.ReadDirectionMove(Convert.FromHexString("006400807F807F000000"), out _));
    }

    [Fact]
    public void Echo_is_the_object_header_then_the_direction_and_the_cell()
    {
        byte[] wire = InstanceMovementPoe2.DirectionMoveEcho(0x1000, 127, -127, 200, 200);

        Assert.Equal("0064" + "00001000" + "00000000" + "00" + "0000" + "807F" + "BF81" + "80C8" + "80C8" + "00",
            Convert.ToHexString(wire));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(63)]
    [InlineData(-64)]
    [InlineData(64)]
    [InlineData(-8192)]
    [InlineData(0x1fff)]
    [InlineData(-0x100000)]
    [InlineData(0x3ffffff)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void Compact_int_reads_back_what_the_writer_wrote(int value)
    {
        var w = new LoginWriter();
        InstanceProtocol.CompactInt(w, value);
        byte[] bytes = w.ToArray();
        int at = 0;

        Assert.True(InstanceMovementPoe2.TryReadCompactInt(bytes, ref at, out int read));
        Assert.Equal(value, read);
        Assert.Equal(bytes.Length, at);
    }

    // COMBAT-53: deterministic fight replay with walking, dodge rolls, and body blocking.
    // Compares server walk/action cells against a client-side path estimate (ClientPathfinder.Line),
    // records each correction with (Time, Distance, Cause), verifies repeatability across two runs,
    // and enforces the recorded upper bound.
    private sealed record PositionCorrection(double Time, int Distance, string Cause);

    [Fact]
    public void Fight_replay_counts_position_corrections_deterministically_by_cause_within_budget()
    {
        static List<PositionCorrection> Replay()
        {
            const int W = 120, H = 120;
            var grid = new byte[W * H];
            for (int y = 5; y < H - 5; y++)
                for (int x = 5; x < W - 5; x++)
                    grid[y * W + x] = 5;

            var variety = new GameServer.Core.World.Poe2Monsters.Variety(
                "Metadata/Monsters/Zombies/Zombie", 1, [.. MonsterObjectPoe2.BaseComponents],
                AttackSpeed: 2000, MaximumAttackDistance: 7, MovementSpeed: 10, MaxAgroRange: 90, ObjectSize: 3);
            var monsters = new[]
            {
                new Poe2Monster(variety.Id, 1, 2, new MonsterObjectPoe2(58, 60, 1000, MonsterObjectPoe2.BaseComponents), variety),
                new Poe2Monster(variety.Id, 1, 2, new MonsterObjectPoe2(64, 62, 1000, MonsterObjectPoe2.BaseComponents), variety),
            };
            var skills = Poe2StartingSkills.For(GameServer.Core.Accounts.Poe2Classes.Of(GameServer.Core.Accounts.CharacterClass.Warrior));
            var session = new InstanceSessionPoe2(
                new PlayerObjectPoe2(GridX: 40, GridY: 60, Life: 5000, Skills: skills),
                walkable: (x, y) => x >= 0 && y >= 0 && x < W && y < H && grid[y * W + x] > 0,
                monsters: monsters,
                random: new Random(1))
            {
                MonsterBodiesEnabled = true,
            };
            session.WalkArea = GameServer.Core.World.Poe2Pathfinder.Area.FromGrid(grid, W, H);
            session.Handle(Convert.FromHexString("009A003533F5D53A64F181"), 0);

            static byte[] MovePacket(int dx, int dy)
            {
                var w = new LoginWriter().U16(InstanceMovementPoe2.DirectionMoveId).U8(0);
                InstanceProtocol.CompactInt(w, dx);
                InstanceProtocol.CompactInt(w, dy);
                InstanceProtocol.CompactInt(w, 0);
                InstanceProtocol.CompactInt(w, 0);
                w.U8(0);
                return w.ToArray();
            }

            static byte[] DodgeRollPacket(int tx, int ty) =>
                new LoginWriter().U16(InstanceSkillsPoe2.UseSkillId).U8(0)
                    .U32(unchecked((uint)tx)).U32(unchecked((uint)ty))
                    .U32(Poe2StartingSkills.DodgeRollId).U8(0).U8(0).ToArray();

            var corrections = new List<PositionCorrection>();
            var clientCell = (X: 40, Y: 60);
            string phase = "walking";

            void Check(double t, (int X, int Y) serverCell)
            {
                int dist = Math.Max(Math.Abs(serverCell.X - clientCell.X), Math.Abs(serverCell.Y - clientCell.Y));
                if (dist > 0)
                {
                    corrections.Add(new PositionCorrection(Math.Round(t, 3), dist, phase));
                    // Client snaps to server correction along ClientPathfinder.Line endpoint.
                    clientCell = GameServer.Core.World.ClientPathfinder.Line(clientCell, serverCell).Last();
                }
            }

            // Phase 1: open walking east (0.0 -> 0.5s)
            phase = "walking";
            session.Handle(MovePacket(127, 0), 0.05);
            for (double t = 0.10; t <= 0.50; t += 0.05)
            {
                session.Tick(t);
                clientCell = (clientCell.X + 1, clientCell.Y);
                Check(t, session.Walk.Cell(t));
            }
            session.Handle(MovePacket(0, 0), 0.55);
            Check(0.55, session.Walk.Cell(0.55));

            // Phase 2: dodge roll south-east (0.60 -> 1.20s)
            phase = "dodge_roll";
            session.Handle(DodgeRollPacket(clientCell.X + 12, clientCell.Y + 6), 0.60);
            for (double t = 0.65; t <= 1.20; t += 0.05)
            {
                session.Tick(t);
                Check(t, session.Walk.Cell(t));
            }

            // Phase 3: body blocking — walk straight through the monster pack (1.25 -> 2.00s)
            phase = "body_blocking";
            session.Handle(MovePacket(127, 0), 1.25);
            for (double t = 1.30; t <= 2.00; t += 0.05)
            {
                session.Tick(t);
                clientCell = (clientCell.X + 1, clientCell.Y);
                Check(t, session.Walk.Cell(t));
            }
            session.Handle(MovePacket(0, 0), 2.05);
            Check(2.05, session.Walk.Cell(2.05));

            return corrections;
        }

        var first = Replay();
        var second = Replay();

        // Identical recording produces identical counts and records.
        Assert.Equal(first, second);
        Assert.NotEmpty(first);
        Assert.All(first, c =>
        {
            Assert.True(c.Time >= 0);
            Assert.True(c.Distance > 0);
            Assert.Contains(c.Cause, new[] { "walking", "dodge_roll", "body_blocking" });
        });

        var byCause = first.GroupBy(c => c.Cause).ToDictionary(g => g.Key, g => g.Count());
        Assert.True(byCause.Count >= 2, $"Expected multiple correction causes, got: {string.Join(", ", byCause)}");

        // Fail if total corrections rise above the recorded deterministic baseline.
        const int RecordedBaselineMax = 25;
        Assert.True(first.Count <= RecordedBaselineMax, $"Position corrections rose to {first.Count} (budget {RecordedBaselineMax})");
    }
}
