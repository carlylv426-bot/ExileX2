using GameServer.Core.Protocol.Instance;

namespace GameServer.Core.Tests;

/// <summary>Which sound a charm that goes off has (InstanceSessionPoe2.CharmSound).</summary>
[Collection(SharedState.Name)]
public sealed class CharmSoundPoe2Tests : IDisposable
{
    readonly bool _on = InstanceSessionPoe2.CharmsHeard;
    public void Dispose() => InstanceSessionPoe2.CharmsHeard = _on;

    [Theory]
    [InlineData("Metadata/Items/Flasks/FourCharm1", 963)]      // Thawing
    [InlineData("Metadata/Items/Flasks/FourCharm6", 968)]      // Stone
    [InlineData("Metadata/Items/Flasks/FourCharm12", 974)]     // Golden
    [InlineData("Metadata/Items/Flasks/FourCharm13", null)]    // Cleansing: no row
    [InlineData("Metadata/Items/Flasks/FourCharmOfKills", null)]
    [InlineData("Metadata/Items/Flasks/FourFlaskLife1", null)]
    public void A_charm_has_the_row_of_its_name(string type, int? row)
    {
        InstanceSessionPoe2.CharmsHeard = true;
        Assert.Equal((ushort?)row, InstanceSessionPoe2.CharmSound(type));
        InstanceSessionPoe2.CharmsHeard = false;
        Assert.Null(InstanceSessionPoe2.CharmSound(type));
    }
}
