using System.Buffers.Binary;
using GameServer.Core.Protocol.Instance;
using GameServer.Core.World;
using static GameServer.Core.Tests.SkillsEastWorldPoe2;

namespace GameServer.Core.Tests;

/// <summary>How the objects of the player's skills are turned (Game_POE2_OBJECT_TURNS), as recorded on the official server (29 Dec 2026, 1.0.1).</summary>
[Collection(SharedState.Name)]
public class ObjectTurnsPoe2Tests : SharedState
{
    // The creations of a type: behind the message's 13 bytes the type's hash, the blob's length, its two flag bytes (no base data), x, y and the angle.
    static List<(int X, int Y, float Turn)> Made(IEnumerable<byte[]> sent, string type) => [.. sent
        .Where(m => m[0] == 0x02 && m[1] == 0xf7 && BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(13)) == InstanceEntities.ObjectTypeHash(type))
        .Select(m => (BitConverter.ToInt32(m, 20 + At(m)), BitConverter.ToInt32(m, 24 + At(m)), BitConverter.ToSingle(m, 28 + At(m))))];

    // A length from 0x80 on takes a second byte.
    static int At(byte[] m) => m[17] >= 0x80 ? 1 : 0;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_lightning_rod_faces_away_from_where_its_arrow_was_shot(bool told)
    {
        if (!Ready || !SkillObjectPoe2.Enabled) return;
        InstanceSessionPoe2.ObjectTurnsTold = told;
        var s = InFight("LightningRodPlayer", 20, 1);
        var sent = new List<byte[]>(s.Handle(PresetWorldPoe2.UseAt(Skill, 30, 12), 1));
        for (double t = 1.02; t < 4; t += 0.01) sent.AddRange(s.Tick(t));
        var made = Made(sent, SkillObjectPoe2.LightningRod);
        Assert.NotEmpty(made);
        Assert.Equal(s.LightningRods.Select(r => r.Cell), made.Select(r => (r.X, r.Y)));
        Assert.All(made, r => Assert.Equal(told ? Poe2Projectiles.Facing((200, 200), (r.X, r.Y))!.Value : 0, r.Turn));
    }

    // The convention in which the recorded lines meet: the rod lies from the shot's place towards (sin, -cos) of its angle.
    [Fact]
    public void The_facing_is_the_recorded_one()
    {
        // 0: up the grid (y falls), a quarter turn: x grows.
        Assert.Equal(0, Poe2Projectiles.Facing((200, 200), (200, 190))!.Value, 5);
        Assert.Equal(MathF.PI / 2, Poe2Projectiles.Facing((200, 200), (210, 200))!.Value, 5);
    }

    [Theory]
    [InlineData(InstanceSessionPoe2.RodBurstModel, true)]
    [InlineData(InstanceSessionPoe2.ThunderBoltModel, true)]
    [InlineData(InstanceSessionPoe2.ThunderReadySound, false)]      // 0 in all 439
    public void Bursts_and_bolts_are_turned_at_random_and_sounds_are_not(string model, bool turned)
    {
        var s = GroundEffectsPoe2Tests.Player();
        float[] Turns() => [.. Made(Enumerable.Range(0, 8).Select(n => s.ShowEffect(model, (200 + n, 200), n, 1)), InstanceSessionPoe2.ReleasedEffectType).Select(e => e.Turn)];
        InstanceSessionPoe2.ObjectTurnsTold = true;
        float[] turns = Turns();
        Assert.Equal(8, turns.Length);
        Assert.Equal(turned ? 8 : 1, turns.Distinct().Count());
        Assert.All(turns, t => Assert.InRange(t, 0, (float)Math.Tau));
        if (!turned) Assert.Equal(0, turns[0]);
        InstanceSessionPoe2.ObjectTurnsTold = false;
        Assert.All(Turns(), t => Assert.Equal(0, t));
    }
}
