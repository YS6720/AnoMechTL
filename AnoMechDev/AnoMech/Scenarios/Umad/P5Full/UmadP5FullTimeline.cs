using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Umad.P5Full;

internal static class UmadP5FullTimeline
{
    // FFLogs MJFfvcmVxTwb49ph fight 7. Phase 5 starts at report time 5,062,432 ms.
    // Use nearest position samples in cast/damage events. Slot order: MT, ST, H1, H2, D1–D4.
    // Phase cuts retain the standalone segments' AI/telegraph lead-in, not an extra countdown.
    // Practice starts 2s before Kefka becomes targetable, not at the start of the full transition.
    // FFLogs actor 90 becomes targetable at 5,062,433 ms, 1 ms after its phase marker.
    private const float OpeningUntargetableDuration = 2f;
    internal const float OpeningTargetable = 0.001f;
    internal const float FloodLead = 1f;
    internal const float CelestriadLead = 1f;
    internal const float ExaflaresLead = 3f;
    internal const float ForsakenLead = 3.21f;
    private const float ForsakenCast = 149.576f;
    internal const float LastFellBeforeExaflares = 98.119f;
    internal const float Enrage = 194.217f;

    // The Forsaken section owns the enrage, on its own clock (0 = the Forsaken cut).
    internal const float ForsakenNullAt = Enrage - (ForsakenCast - ForsakenLead);
    internal const float ForsakenNullCast = 26f;
    private const float CastEndPoll = 0.1f;

    internal enum Part { Opening, Flood, Celestriad, Exaflares, Forsaken }

    internal readonly record struct Pose(short X, short Z, short Heading)
    {
        internal Vector3 Position => new(X / 100f, 0f, Z / 100f);
        internal float Rotation => Radians(Heading);
    }

    internal readonly record struct Status(byte Slot, ushort Id, float Remaining);

    internal sealed record Cut(Part Part, string Key, string Label, float Cast, float Lead,
                               short BossHeading, Pose[] Party, Status[] Statuses)
    {
        internal float At => Cast - Lead;
        internal float BossRotation => Radians(BossHeading);
    }

    internal sealed record Repeater(float Cast, float[] Hits);
    internal readonly record struct FellWave(float Cue, float Hit);
    internal sealed record FellGroup(PartyRole Tank, float Rally, FellWave[] Waves)
    {
        // The Exaflares and Forsaken cuts are inside a Fell Forces group, not between groups.
        internal ReadOnlySpan<FellWave> From(float at)
        {
            var i = 0;
            while (i < Waves.Length && Waves[i].Hit < at) ++i;
            return Waves.AsSpan(i);
        }
    }

    internal readonly record struct Orchestra(float Cast, float Spread, float Debuffs, float Reprise,
                                               float Bait, float Resolve, PartyRole FlareTank)
    {
        internal PartyRole HolyTank => FlareTank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
    }

    // Read bar starts from begincast, visual cues from cast, and snapshots from calculateddamage.
    private static readonly Repeater[] Repeaters =
    [
        new(3.112f, [8.189f, 8.856f, 9.576f, 10.279f]),
        new(85.016f, [90.091f, 90.805f, 91.475f, 92.188f]),
    ];

    private static readonly FellGroup[] FellGroups =
    [
        new(PartyRole.MainTank, 10.279f, [new(12.242f, 13.043f), new(15.402f, 16.206f), new(18.530f, 19.335f)]),
        new(PartyRole.MainTank, 45.562f, [new(49.140f, 49.941f), new(52.262f, 53.067f)]),
        new(PartyRole.MainTank, 92.188f, [new(94.148f, 94.952f), new(97.316f, LastFellBeforeExaflares)]),
        new(PartyRole.OffTank, 137.635f, [new(141.211f, 142.013f), new(144.324f, 145.127f), new(147.438f, 148.240f)]),
    ];

    private static readonly Orchestra[] Orchestras =
    [
        new(32.833f, 38.666f, 39.256f, 40.936f, 41.795f, 45.312f, PartyRole.OffTank),
        new(124.867f, 130.747f, 131.326f, 133.019f, 133.911f, 137.385f, PartyRole.MainTank),
    ];

    internal static ReadOnlySpan<Repeater> UltimaRepeaters => Repeaters;
    internal static ReadOnlySpan<FellGroup> FellForces => FellGroups;
    internal static ReadOnlySpan<Orchestra> MaddeningOrchestras => Orchestras;

    internal readonly record struct ForsakenWave(float MarkerAt, float PuddleAt, float BondsAt,
        Vector2 Via, Vector2 Stack, Vector2 Ground1, Vector2 Ground2);

    internal readonly record struct ForsakenMove(float At, Vector2 To, float By);

    // Yan: 2 -> 3 -> 4 -> 1 -> 2. Use the gaps between 13.5y grid centres, not
    // preset-specific waymark radii. Keep north open for the last crossing.
    internal static readonly Vector2 ForsakenWait = new(6.75f, -6.75f);
    internal const float ForsakenWaitBy = 10f;
    // Each marker starts two equal 7.29y legs around the centre hole, run without a stop at the bend.
    // 1.35s keeps every leg inside AiManager's 4-6 y/s pacing even with 0.3y jitter at both ends
    // (about 4.8-5.9 y/s); a slower leg would hit the 4 y/s floor, arrive early and stand still.
    internal const float ForsakenLegTime = 1.35f;
    // Turn before reaching the bend, so Movement never arrives there and drops its run animation.
    // The cut corner stays more than 8y from the centre hole.
    internal const float ForsakenTurnLead = 0.1f;
    private static readonly ForsakenWave[] ForsakenWaves =
    [
        new(13.20f, 13.28f, 18.32f, new(9.5f, 0f), new(6.75f, 6.75f),
            new(-13.5f, 13.5f), Vector2.Zero),
        new(21.39f, 21.48f, 26.47f, new(0f, 9.5f), new(-6.75f, 6.75f),
            new(13.5f, 13.5f), new(13.5f, -13.5f)),
        new(29.55f, 29.63f, 34.62f, new(-9.5f, 0f), new(-6.75f, -6.75f),
            new(0f, 13.5f), new(-13.5f, -13.5f)),
        new(37.69f, 37.78f, 42.78f, new(0f, -9.5f), ForsakenWait,
            new(0f, -13.5f), new(13.5f, 0f)),
    ];

    internal static ReadOnlySpan<ForsakenWave> Forsaken => ForsakenWaves;

    private static readonly ForsakenMove[] ForsakenMoves = BuildForsakenRoute();
    internal static ReadOnlySpan<ForsakenMove> ForsakenRoute => ForsakenMoves;

    private static ForsakenMove[] BuildForsakenRoute()
    {
        var moves = new ForsakenMove[1 + ForsakenWaves.Length * 2];
        var i = 0;
        // Full P5's last Fell Forces hit resolves inside the lead-in, before this rally starts.
        moves[i++] = new(ForsakenLead, ForsakenWait, ForsakenWaitBy);
        foreach (var wave in ForsakenWaves)
        {
            var bend = wave.MarkerAt + ForsakenLegTime;
            moves[i++] = new(wave.MarkerAt, wave.Via, bend);
            moves[i++] = new(bend - ForsakenTurnLead, wave.Stack, bend + ForsakenLegTime);
        }
        return moves;
    }

    // The bar runs on the client's clock, which Game.EventTimeScale doesn't scale, so the nominal
    // cast time alone can come up while the boss is still casting.
    internal static void WhenCastEnds(EventScheduler events, float nominalEnd, Func<bool> busy, Action ended)
    {
        events.Add(nominalEnd, Check);

        void Check()
        {
            if (busy()) events.Add(CastEndPoll, Check);
            else ended();
        }
    }

    // Measured from live XZ, not from the assigned spread spots. A player can steal a bait.
    internal static int ClosestOrchestraBaits(ReadOnlySpan<Vector2> positions, int alive, Vector2 boss)
    {
        var mask = 0;
        for (var pick = 0; pick < 3; ++pick)
        {
            var nearest = -1;
            var nearestDistance = float.PositiveInfinity;
            for (var slot = (int)PartyRole.RegenHealer; slot < positions.Length; ++slot)
            {
                if (((alive & ~mask) & (1 << slot)) == 0) continue;
                var distance = Vector2.DistanceSquared(positions[slot], boss);
                if (distance >= nearestDistance) continue;
                nearestDistance = distance;
                nearest = slot;
            }
            if (nearest < 0) break;
            mask |= 1 << nearest;
        }
        return mask;
    }

    private static readonly Cut[] Cuts =
    [
        new(Part.Opening, "full", "開場", 0f, OpeningUntargetableDuration - OpeningTargetable, -472,
            [new(-28,-755,-479), new(2,-745,-470), new(-562,561,-310), new(-464,568,-718),
             new(530,579,-635), new(546,533,-546), new(555,555,-260), new(488,524,-684)], []),
        new(Part.Flood, "flood", "Flood（起點 18.643s）", 19.643f, FloodLead, -786,
            [new(-28,-684,-483), new(2,-634,-470), new(-507,503,-708), new(-522,526,-708),
             new(488,579,-228), new(659,499,-234), new(555,555,-236), new(436,506,-229)], []),
        new(Part.Celestriad, "celestriad", "Celestriad（起點 53.500s）", 54.500f, CelestriadLead, -159,
            [new(-10,-742,-473), new(570,-654,-400), new(-459,582,-720), new(-602,585,-706),
             new(549,652,-382), new(527,658,-225), new(597,610,-235), new(542,567,-234)],
            [new(0,2941,0.547f), new(2,2941,0.547f), new(3,2941,0.547f), new(4,2941,0.547f),
             new(5,2941,0.547f), new(6,2941,0.547f), new(7,2941,0.547f)]),
        new(Part.Exaflares, "exaflares", "Exaflares（起點 96.545s）", 99.545f, ExaflaresLead, -159,
            [new(-13,-608,-474), new(27,-587,-467), new(-449,585,-724), new(-451,666,-726),
             new(607,576,-239), new(625,571,-448), new(588,613,-234), new(518,616,-228)],
            [new(0,2903,4.738f), new(1,2903,4.693f), new(2,2998,4.738f), new(3,2998,4.693f),
             new(4,2902,4.693f), new(5,2902,4.738f), new(6,2998,4.738f), new(7,2998,4.693f)]),
        new(Part.Forsaken, "forsaken", "Forsaken（起點 146.366s）", ForsakenCast, ForsakenLead, -786,
            [new(-510,-498,-555), new(-1,-756,-472), new(-404,600,-175), new(-400,713,-735),
             new(525,588,-785), new(658,527,-243), new(607,549,-499), new(573,643,-231)], []),
    ];

    internal static ReadOnlySpan<Cut> Starts => Cuts;

    internal static ReadOnlySpan<Cut> From(string key)
    {
        for (var i = 0; i < Cuts.Length; ++i)
            if (Cuts[i].Key == key)
                return Cuts.AsSpan(i);
        throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown UMAD P5 starting point.");
    }

    private static float Radians(short heading) => MathF.IEEERemainder(heading / 100f, MathF.Tau);
}
