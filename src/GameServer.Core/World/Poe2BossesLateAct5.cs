namespace GameServer.Core.World;

/// <summary>What the Act 5 bosses' skills need said beside their data (GrantedEffects ids, the campaign bosses' and their map
/// copies'): which are no moves of their own, and which hit an action fires where <see cref="TriggeredBy"/>'s words mislead.
/// Read from the ids and the bosses' .act files (build 27491293): inferred, as the client names no such link.</summary>
public static partial class Poe2BossesLate
{
    /// <summary>Skills with an animation key that the AI does not pick: parts another move fires, whose key the boss's .act lacks
    /// or that share the key of the move, without a cooldown of their own; and moves the server cannot end yet.</summary>
    public static readonly IReadOnlySet<string> LeftOut = new HashSet<string>(StringComparer.Ordinal)
    {
        // Lumerius: no SpellAreaOfEffect in his .act, and SpellProjectile only in stance3; the cannon and the orbs fire them.
        "EDSLumeriusBossDescryCannonShot", "MPSLumeriusBossAntiGravProj", "MPSLumeriusBossAntiGravSnipeProj",
        "EDSLumeriusBossP2DescryClapImpact", "EDSLumeriusBossP2FireDonutDescryExplosion", "EDSLumeriusBossP2LightningDonutDescryExplosion",
        // Lumerius's lightning donut is still left out (CTS5LumeriusBossP2LightningDonutOfDestruction); his fire donut
        // (CTS4LumeriusBossP2FireDonutOfDestruction) is served with LumeriusBossDescryDonutBlocker cover and its exit skill.
        "CTS5LumeriusBossP2LightningDonutOfDestruction",
        // Nero: no HeavyStrike and no SpellAreaOfEffect in his .act.
        "GAHighPriestLasersStaffSlam", "GAHighPriestLasersStaffSlamCorrupted", "EDSTwilightOrderHighPriestPizzaStrike",
        // Thrax: the ends of his combo (clips of stance3) and of his channelled smashes.
        "GACyclopsBossComboEndClose", "GACyclopsBossComboEndMid", "GACyclopsBossComboEndFar",
        "GACyclopsBossHulkSmashTriggered", "GSCyclopsBossFlameSmashTriggered",
        // Caelus calls back swords that are not served, every 5 s.
        "EASImperialGraveyardKnightRecallSwords",
        // The Vermin Lord: the roll's strikes and the thrown vomit's daemon, on the keys of EAARatKingRollingSlam and EASRatKingVomitBall.
        "GARatKingRollingSlam", "MDRatKingVomit",
        // Paulius: ten times his hit in a circle of 180 cells, and the cover from it is a shield (hammer_fall_01's make_shield, use_shield)
        // that is not served; the end of his shield throw, which comes back by itself.
        "EAAPauliusMaceOfTheGods", "GAPauliusMaceOfTheGods", "EASPauliusCatchShield",
        // The Profane Colossus: no SpellAreaOfEffectChaos in his .act; his goo monsters slam.
        "EDAFountainStatueBossGooMonsterSlam",
        // Odyg: no SpellAreaOfEffect in his .act; the wall is a daemon's (HarbourGuardBossFlamewallDaemon).
        "EDSHarborBossFlamewall",
        // Armando: no SpellProjectile in his .act, the smoke he breathes; the retreat's smoke and the beam to his minions, on the
        // keys of EASDwarvenPipeBossForwardSmokeRetreat and of the spotlight.
        "MPSDwarvenPipeBossRadialSmoke", "MPSDwarvenPipeBossForwardSmoke", "MPSDwarvenPipeBossForwardSmokeRetreat",
        "TBDwarvenPipeBossSummonSmokeBeam",
        // His spotlight burns the arena but for two circles of light (his .ot's spot_lights) that are not served.
        "EASDwarvenPipeBossSpotLight",
        // Siro: no SpellAreaOfEffect in his .act, the ticks of his whirling blade.
        "GAWhirlingBladeTickDamage", "GAWhirlingBladeTickDamage2", "GAWhirlingBladeTickDamageWide",
        // His warcry deals no damage (base_deal_no_damage): it empowers the move after it, whose clips are stance3's. No skill of his
        // leads there, and only those clips end the glow the client gives him with the warcry.
        "GAGemlingBossEmpoweringWarcry", "MDGemlingBossWhirlingBladeEmpowered", "GemlingBossGemBlastComboEmpowered",
        "GPGemlingBossPorcupineNovaEmpowered",
        // Magnus: no Cleave in his .act; the cyclone's twin without its cooldown; the performance, which has none either and most
        // likely begins the time he is immortal (his .ot's state and his bells'): the bells are not served, so nothing would end it.
        "TwilightOrderTenderizerCleave", "GATwilightOrderTenderizerCycloneNOCD", "GATwilightOrderTenderizerBeginPerformance",
    };

    /// <summary>The hit an action fires, by the action's id; "" for none.</summary>
    public static readonly IReadOnlyDictionary<string, string> Triggers = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["EAALumeriusBossInwardsDonutSlam"] = "GALumeriusBossInwardDonut1",
        ["EAALumeriusBossP2HoverSlam"] = "GALumeriusBossP2HoverSlamDescryImpact",
        ["CTS4LumeriusBossP2FireDonutOfDestruction"] = "",
        // Nero: the words of his name alone would give every action the lasers' impact.
        ["EASTwilightOrderHighPriestLasers"] = "GAHighPriestLasersStaffSlam",
        ["EASTwilightOrderHighPriestDemonLasers"] = "GAHighPriestLasersStaffSlamCorrupted",
        ["EASTwilightOrderHighPriestRuneTeleport"] = "", ["EASTwilightOrderHighPriestRuneTeleportMulti"] = "",
        ["EASTwilightOrderHighPriestRuneDemonTeleport"] = "", ["EASTwilightOrderHighPriestDemonSummon"] = "",
        ["EASCyclopsBossBallThrowFire"] = "GACyclopsBossBallSmack",
        // Caelus: a daemon's sword (it strikes by its own skill, DaemonPathPoe2), a clone's cleave and a burning ground, of which his own skills have no part.
        ["MDImperialGraveyardKnightTrackingSword"] = "", ["EASImperialGraveyardKnightPhysSwordFlicker"] = "",
        ["EASImperialGraveyardKnightFireSwordDegen"] = "",
        // Paulius: the thrown shield, whose hit his skills do not have.
        ["EASPauliusStolenShield"] = "",
        // Phanos throws three orbs; only the divine one's impact is among his skills.
        ["EASFallenGodDivineBeam"] = "GSFallenGodDivineProjImpact", ["EASFallenGodChaosBeam"] = "", ["EASFallenGodExaltBeam"] = "",
        // The Profane Colossus: the eruption leaves goop, his combo's first strike is not its part.
        ["EASFountainStatueBossGoopEruption"] = "",
        // Odyg: flame_wall_01's stomp (the wall is a daemon's), charge_end's charge_bash.
        ["EASHarborBossFlamewall"] = "GAHarborBossFlamewallStomp", ["TCHarborBossCharge"] = "GAHarborBossChargeBash",
        // Armando lights the smoke at the end of each breath; upwards_smoke_01 throws it up (sunder_proj). Neither his minions nor
        // his smoke clones are among his skills.
        ["EASDwarvenPipeBossForward"] = "GSDwarvenPipeBossSmokeExplosion", ["EASDwarvenPipeBossLeft"] = "GSDwarvenPipeBossSmokeExplosion",
        ["EASDwarvenPipeBossRight"] = "GSDwarvenPipeBossSmokeExplosion",
        ["EASDwarvenPipeBossRadialSmoke"] = "GSDwarvenPipeBossRadialSmokeExplosion",
        ["EASDwarvenPipeBossBigSmokeCloud"] = "GADwarvenPipeBossUpwardProjImpact",
        ["EASDwarvenPipeBossSummonMinions"] = "", ["EASDwarvenPipeBossSummonSmokeClones"] = "",
        // Siro's plain blade: the words would give it the empowered one's nova.
        ["MDGemlingBossWhirlingBlade"] = "GAWhirlingBladeTickDamage",
        // What the action's GeometryTrigger row (+0x00, bosses.json "trigger") names, where the words gave another skill. A shape:
        ["GTIgnagdukSpikeCascadeRight"] = "GSIgnagdukSpikeCascade2", ["GTIgnagdukBoneBlast"] = "GSIgnagdukBoneBlast",
        ["GTArenaBeastBossShockwave"] = "GAArenaBeastBossShockwave", ["GTBreachHandMageEnergyEruption"] = "GSBreachHandMageEnergyEruption",
        ["GTEzomyteReaperLightningStrike"] = "GSEzomyteReaperLightningStrike",
        ["GTAsalaUpwardArrowsLarge"] = "GSAsalaBowRainBig", ["GTVampireAsalaUpwardArrowsLarge"] = "GSVampireAsalaBowRainBig",
        ["GTBaronCorruptWolfMoonbeams"] = "GSBaronCorruptWolfMoonbeam", ["GTBaronMapCorruptedBeamIntermittent"] = "GSBaronCorruptWolfMoonbeamRed",
        ["GTBirdStorm"] = "GAMutantBirdBirdStorm", ["GTTriangleSlamEdgeBlasts"] = "GSVaalStatueBossRectangleCascades",
        ["GTBreachHandMageChaosVolley"] = "GSBreachHandMageChaosImpact", ["GTBreachHandMageLightningVolley"] = "GSBreachHandMageLightningImpact",
        ["GTCyclopsSpiderBossDangerZone"] = "GSCyclopsSpiderVerisiumStormImpact", ["GTCyclopsSpiderBossDangerZoneFocused"] = "GSCyclopsSpiderVerisiumStormImpact",
        ["GTCyclopsSpiderBossDangerZonePhase2"] = "GSCyclopsSpiderVerisiumStormImpact",
        ["GTExpeditionApparitionOrb"] = "GSExpeditionApparitionGroundHand", ["GTExpeditionApparitionStormCall"] = "GSExpeditionApparitionStormCall",
        ["GTFallenKnightUltimatePhaseEffects"] = "GSFallenKnightUltimatePhaseEffects",
        ["GTImperialGraveyardKnightLightningSwordCleaveExplosions"] = "GSImperialGraveyardKnightLightningSwordCleaveExplosion",
        ["GTRattleCageFallingRocks"] = "GARattleCageSingleRock", ["GTRattleCageFallingRocksTargetPlayers"] = "GARattleCageSingleRock",
        ["GTVampireQueenDelayedBlastSmallCross"] = "GSVampireQueenDelayedBlastSmall", ["GTVampireQueenDelayedBlastSmallRing"] = "GSVampireQueenDelayedBlastSmall",
        ["GTWifeMonsterBoneWallStorm"] = "GSWifeMonsterBoneStorm",
        // A summons, which strikes nobody:
        ["GTPerennialKingCorruptionTotems"] = "", ["GTPerennialKingVolatileBeetles"] = "",
        ["GTSwollenMillerZombieSummon"] = "", ["GTCarrionCroneWolfSummon"] = "", ["RustKingBossSummonSkeletonsGT"] = "",
        ["GTWifeMonsterBoneWall"] = "", ["GTVampireQueenBoneWall"] = "",
        ["GTDredgeFiendShamanBossZombieLeft"] = "", ["GTDredgeFiendShamanBossZombieRight"] = "", ["GTDredgeFiendShamanBossZombieBullrush"] = "",
        ["GTDredgeFiendShamanBossZombieWall"] = "", ["GTDredgeFiendShamanBossZombieCircleOffensive"] = "", ["GTDredgeFiendShamanBossZombieCircleDefensive"] = "",
    };

    /// <summary>Parts whose shape starts where they go off (its point 12, the start position), at what the move left there and not
    /// at the boss: Armando's smoke. The server has no smoke, so they go off where he aims (ours).</summary>
    public static readonly IReadOnlySet<string> AtTarget = new HashSet<string>(StringComparer.Ordinal)
    {
        "GSDwarvenPipeBossSmokeExplosion", "GSDwarvenPipeBossRadialSmokeExplosion",
    };

    // ---- Lumerius's Fire Donut of Destruction (BOSS-58) -----------------------------------------------------------------

    public const string LumeriusFireDonutMove = "CTS4LumeriusBossP2FireDonutOfDestruction",
        LumeriusFireDonutExit = "CTS3LumeriusBossP2ExitFireDonut",
        LumeriusFireDonutExplosion = "EDSLumeriusBossP2FireDonutDescryExplosion",
        LumeriusDonutBlockerType = "Metadata/Monsters/Domerius/Objects/LumeriusBossDescryDonutBlocker",
        LumeriusDonutBlockerModel = "Metadata/Effects/Spells/monsters_effects/Act5_FOUR/PauliusAndEssie/spell_sheild.ao",
        LumeriusDonutFireType = "Metadata/Monsters/Domerius/Objects/LumeriusBossDescryDonutFire",
        LumeriusDonutFireModel = "Metadata/Effects/Spells/monsters_effects/Act5_FOUR/Lumerius/ao/donut_wall_segment.ao";

    /// <summary>LumeriusBossDescryDonutBlocker.ot components in creation order (4 serialized, 0 client-only).</summary>
    public static readonly IReadOnlyList<string> LumeriusDonutBlockerComponents =
        ["Positioned", "BaseEvents", "Animated", "TriggerableBlockage"];

    /// <summary>LumeriusBossDescryDonutFire.ot components in creation order (4 serialized + client-only Render).</summary>
    public static readonly IReadOnlyList<string> LumeriusDonutFireComponents =
        ["Positioned", "BaseEvents", "Animated", "StateMachine"];

    /// <summary>Client timings and geometry for Lumerius's Fire Donut (phase2_elemental_donut_start_01 and
    /// phase2_elemental_donut_end_01): start slam at 1.5 s (32 cells wide); exit clip lasts 6.4 s with slam at 4.1 s
    /// and final burst at 5.2 s (800 units ≈ 74 cells); each LumeriusBossDescryDonutFire wall piece blows an inward flame
    /// cone of 88 cells and 35 degrees. Wall piece count (8) and ring placement are server-side estimates because the
    /// client files do not specify the number or coordinates of the wall pieces.</summary>
    public const double LumeriusDonutStartSlamSeconds = 1.5,
        LumeriusDonutStartSlamRadius = 32,
        LumeriusDonutExitSeconds = 6.4,
        LumeriusDonutExitSlamSeconds = 4.1,
        LumeriusDonutExitBurstSeconds = 5.2,
        LumeriusDonutRadius = 74,
        LumeriusDonutFireConeRange = 88,
        LumeriusDonutFireConeDegrees = 35;

    public const int LumeriusDonutBlockerDistance = 16,
        LumeriusDonutFireWallCount = 8;

    /// <summary>Whether <paramref name="player"/> stands inside the inward flame cone blown by a
    /// <c>LumeriusBossDescryDonutFire</c> wall piece at <paramref name="wall"/> aiming toward <paramref name="boss"/>
    /// (range <see cref="LumeriusDonutFireConeRange"/> cells, total angle <see cref="LumeriusDonutFireConeDegrees"/>°).</summary>
    public static bool InDonutFireCone((int X, int Y) wall, (int X, int Y) boss, (int X, int Y) player)
    {
        double ax = boss.X - wall.X, ay = boss.Y - wall.Y;
        double alen = Math.Sqrt(ax * ax + ay * ay);
        if (alen < 1e-6) return false;
        double px = player.X - wall.X, py = player.Y - wall.Y;
        double plen = Math.Sqrt(px * px + py * py);
        if (plen > LumeriusDonutFireConeRange) return false;
        if (plen < 1e-6) return true;
        double cosHalf = Math.Cos((LumeriusDonutFireConeDegrees * 0.5) * Math.PI / 180.0);
        double dot = (px * ax + py * ay) / (plen * alen);
        return dot >= cosHalf;
    }
}
