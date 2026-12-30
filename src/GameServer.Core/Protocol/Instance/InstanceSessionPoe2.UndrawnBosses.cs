namespace GameServer.Core.Protocol.Instance;

/// <summary>
/// The bosses the client creates undrawn. GreatWhiteOne.ot declares the shared state <c>visible</c> without a value, so 0, and
/// <c>on_or_create_state_visible_0 = { DisableRendering(); }</c>: until the server sets it to 1 he fights, is hit and dies unseen (played, 1.0.1,
/// 29 Dec 2026). Set as his fight starts, with the entrance that brings him out of the sand (emerge_breaching_01); when the official server
/// does is not recorded. His map copy has the same .ot. The later forms of Tavakai and Jamanra, hidden by <c>invis</c>, are shown by their scripts.
/// </summary>
public sealed partial class InstanceSessionPoe2
{
    internal const string DrawnState = "visible";
    private static readonly string[] CreatedUndrawn = ["Metadata/Monsters/GreatWhiteOne/GreatWhiteOne", "Metadata/Monsters/GreatWhiteOne/GreatWhiteOneMAP_"];

    // Tells the client to draw the i-th boss if his type is created undrawn.
    private IEnumerable<byte[]> DrawBoss(int i, BossContextPoe2 ctx) =>
        CreatedUndrawn.Contains(_monsters[i].VarietyId, StringComparer.OrdinalIgnoreCase) ? ctx.SetState(DrawnState, 1) : [];
}
