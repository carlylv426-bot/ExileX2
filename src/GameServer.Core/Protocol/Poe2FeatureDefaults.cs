using System.Reflection;

namespace GameServer.Core.Protocol;

/// <summary>The features that are on in a started server unless its environment says otherwise: <c>Game_POE2_…=0</c> turns one off.
/// The code reads each as on only with "1", and the tests ask for what they need, so the servers' module initializers set the
/// missing ones here, before the first static field reads its variable. In a test process, which only loads the server's assembly, nothing is set.</summary>
public static class Poe2FeatureDefaults
{
    public static readonly IReadOnlyList<string> On =
    [
        "ASCENDANCY", "BOSSES", "CAMPAIGN_START", "CHECKPOINT_CURRENT", "CHESTS", "CHEST_RARITY", "COMBAT_RULES", "CONTAGION_DEBUFF",
        "ENDGAME", "FLASK_BUFF", "GROUND_EFFECTS", "GROUND_OBJECTS", "GUILDS", "LATER_ACTS", "MONSTER_DEATH_ACTIONS", "MONSTER_MODS",
        "MONSTER_SKILLS", "MTX_DRAW", "OPEN_SCREENS", "PASSIVE_DAMAGE", "PASSIVE_RULES", "PLAYER_AILMENTS", "PROGRESSION_RULES",
        "QUEST_OBJECTS", "RANGED_TARGET", "STUN", "STUN_BAR",
    ];

    /// <summary>Sets what is missing when <paramref name="server"/> is the program that was started.</summary>
    public static void Apply(Assembly server)
    {
        if (Assembly.GetEntryAssembly() != server) return;
        foreach (var (name, value) in Missing(Environment.GetEnvironmentVariable)) Environment.SetEnvironmentVariable(name, value);
    }

    /// <summary>The variables to set: those of <see cref="On"/> the environment does not name.</summary>
    public static IEnumerable<(string Name, string Value)> Missing(Func<string, string?> read) =>
        On.Select(n => "Game_POE2_" + n).Where(n => string.IsNullOrEmpty(read(n))).Select(n => (n, "1"));
}
