using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Umad.UmadP5ForsakenNull.Constants;

namespace AnoMech.Scenarios.Umad.P5Full;

internal static class UmadP5FullActions
{
    private static readonly VulnSpec MagicVulns = UmadActions.MagicVulns;
    private static readonly IEnemyActionEffect ShortVuln = ApplyStatus(StatusId.MagicVulnerabilityUp, 0.96f);

    // The intended solo soak must pass before Game.Kill, which records an attempted KO even in invuln.
    private static readonly VulnSpec TankInvulns = MagicVulns with
    {
        Protections = [82, SimParty.InvulnStatusId, 810, 1836], // PLD, WAR/AI, DRK, GNB
    };

    internal static readonly EnemyAction RepeaterCast = new(ActionId.UltimaRepeater);
    internal static readonly EnemyAction RepeaterHit = new(ActionId.UltimaRepeater_BB41)
    {
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.49f },
    };

    internal static readonly EnemyAction FellCue = new(ActionId.UnknownC652)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
    };
    internal static readonly EnemyAction FellTank = new(ActionId.FellForces_C653)
    {
        // The logged unshared tank hit was ~825k, versus ~410k each when both shared it.
        Effects = [Damage(MagicVulns, TankBuster.MinMit(0.22f), split: Stack(2, TankBuster.MinMit(0.60f))), ShortVuln],
        Timing = new() { DamageDelay = 0.67f },
    };
    internal static readonly EnemyAction FellHealer = FellRole(ActionId.FellForces, 2, 0.67f);
    internal static readonly EnemyAction FellDps = FellRole(ActionId.FellForces_C655, 4, 0.55f);

    internal static readonly EnemyAction OrchestraCast = new(ActionId.MaddeningOrchestra);
    internal static readonly EnemyAction OrchestraReprise = new(ActionId.MaddeningOrchestra_BB51);
    internal static readonly EnemyAction OrchestraTankSpread = new(ActionId.Flare)
    {
        Effects = [Damage(MagicVulns, TankBuster), ShortVuln],
        Timing = new() { DamageDelay = 0.64f },
    };
    internal static readonly EnemyAction OrchestraHolyBait = new(ActionId.Holy)
    {
        // Holy's longer vulnerability makes double-baiting or clipping a prior victim fail.
        Effects = [Damage(MagicVulns), ApplyStatus(StatusId.MagicVulnerabilityUp, 3.96f)],
        Timing = new() { DamageDelay = 0.64f },
    };
    internal static readonly EnemyAction OrchestraTankStack = new(ActionId.ChaoticFlare)
    {
        Effects = [Damage(MagicVulns, TankBuster, split: Stack(2)), ShortVuln],
        Timing = new() { DamageDelay = 0.65f },
    };
    internal static readonly EnemyAction OrchestraFinalFlare = new(ActionId.FlareDiffusion)
    {
        // The flare owner takes the outer-distance tank hit. Other players take proximity
        // damage inside the Action row's 25y circle; the log's 10.5y overlap required invuln.
        Effects = [OnTarget(Damage(TankInvulns, TankBuster)), OnOthers(Damage(TankInvulns, split: Falloff(15f))), ShortVuln],
        Timing = new() { DamageDelay = 0.65f },
    };
    internal static readonly EnemyAction OrchestraFinalHoly = new(ActionId.ChaoticHoly)
    {
        Effects = [Damage(TankInvulns, TankBuster, split: Stack(2)), ShortVuln],
        Timing = new() { DamageDelay = 0.65f },
    };

    private static EnemyAction FellRole(uint actionId, int count, float impactDelay) => new(actionId)
    {
        Effects = [Damage(MagicVulns, split: Stack(count)), ShortVuln],
        Timing = new() { DamageDelay = impactDelay },
    };
}
