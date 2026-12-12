using System;
using System.Numerics;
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
    internal const float LastFellBeforeExaflares = 98.119f;
    internal const float Enrage = 194.217f;
    internal const float End = 209.491f;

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

    internal readonly record struct ForsakenWave(float MarkerAt, float BondsAt, Vector2 Stack,
        (float At, Vector2 Position)? Via = null);

    // Segment-relative clock. Marker/Bonds times are upstream's; party positions come from the
    // same no-death pull as the phase cuts. The intermediate points skirt the persistent centre puddle.
    internal static readonly Vector2 ForsakenWait = new(0f, 9.5f);
    internal const float ForsakenWaitBy = 10f;
    internal const float ForsakenStackLead = 0.4f;
    private static readonly ForsakenWave[] ForsakenWaves =
    [
        new(13.20f, 18.32f, new(-6.9f, 6.5f)),
        new(21.39f, 26.47f, new(-6.5f, -6.75f), (23.95f, new(-9.4f, 0f))),
        new(29.55f, 34.62f, new(6.75f, -6.7f), (32.20f, new(0f, -9.5f))),
        new(37.69f, 42.78f, new(6.95f, 6.45f), (40.00f, new(9.4f, 0f))),
    ];

    internal static ReadOnlySpan<ForsakenWave> Forsaken => ForsakenWaves;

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
        new(Part.Forsaken, "forsaken", "Forsaken（起點 146.366s）", 149.576f, ForsakenLead, -786,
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
