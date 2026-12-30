using GameServer.Core.World;

// The monsters without a body, or with one by their states (PORTING-POE2.md, "Bodies in the player's way"; InstanceSessionPoe2.StateBodies.cs).
partial class Program
{
    static readonly Lazy<Poe2MonsterBodies> Poe2BodyTable = new(() =>
    {
        var table = Poe2MonsterBodies.Load();
        if (table.Count == 0) Console.WriteLine($"[gateway] no {Poe2MonsterBodies.DefaultPath} (scripts/re/poe2/monster_bodies.py): " +
            "every living monster is in her way on the server, also those the client lets her through, and the Volatile Scarabs stay unseen");
        return table;
    });
}
