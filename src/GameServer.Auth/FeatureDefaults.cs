using System.Runtime.CompilerServices;
using GameServer.Core.Protocol;

static class FeatureDefaults
{
    // Before Program's static fields, which read the switches.
    [ModuleInitializer]
    internal static void Initialize() => Poe2FeatureDefaults.Apply(typeof(FeatureDefaults).Assembly);
}
