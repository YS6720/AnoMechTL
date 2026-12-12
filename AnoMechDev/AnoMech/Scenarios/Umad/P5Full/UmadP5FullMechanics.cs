using System;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Umad.P5Full.UmadP5FullActions;

namespace AnoMech.Scenarios.Umad.P5Full;

internal sealed class UmadP5FullMechanics(SimWorld world, SimEnemy boss, float origin, float start, bool withAi)
{
    private const int Slots = 8;
    private const int FirstNonTank = (int)PartyRole.RegenHealer;
    private const ushort SurpriseFlare = 5350;
    private const ushort SurpriseHoly = 5351;

    private static readonly IAiMove RoleStacks = AiMove.Create(
        new(-0.5f, -7.5f), new(0.5f, -7.5f), new(-6f, 5.5f), new(-5.5f, 6f),
        new(5.5f, 5.5f), new(6.5f, 5.5f), new(5.5f, 6.5f), new(6.5f, 6.5f)).NaturalOrder();

    // Yan: tanks north, H1/D3 west, H2/D4 east and D1/D2 south. Adjacent spots clear a 5y circle.
    private static readonly Vector2[] SpreadSpots =
    [
        new(-3.8f, -9.2f), new(3.8f, -9.2f), new(-9.2f, 3.8f), new(9.2f, 3.8f),
        new(-3.8f, 9.2f), new(3.8f, 9.2f), new(-9.2f, -3.8f), new(9.2f, -3.8f),
    ];
    private static readonly IAiMove OrchestraSpread = AiMove.Create(
        Array.ConvertAll(SpreadSpots, static p => (Vector2?)p)).NaturalOrder();

    private readonly SimParty party = world.Party;
    private readonly AiManager? ai = withAi ? new AiManager(world, upstreamArrival: true) : null;

    internal void Schedule()
    {
        foreach (var repeater in UmadP5FullTimeline.UltimaRepeaters)
        {
            At(repeater.Cast, () => boss.Cast(RepeaterCast));
            foreach (var hit in repeater.Hits)
                At(hit, () => boss.CastFromHelper(RepeaterHit));
        }

        foreach (var group in UmadP5FullTimeline.FellForces)
        {
            var waves = group.From(start);
            if (waves.IsEmpty) continue;
            var tank = group.Tank;
            // A cut inside the group starts in the recorded formation. Close any remaining gap
            // for the pending hit rather than replaying the preceding pulses.
            Move(MathF.Max(group.Rally, start), waves[0].Hit, static () => RoleStacks);
            foreach (var wave in waves)
            {
                At(wave.Cue, () =>
                {
                    boss.SetTarget(party.Get(tank), follow: false);
                    boss.Cast(FellCue);
                });
                At(wave.Hit, () =>
                {
                    CastOn(FellDps, FirstAlive((int)PartyRole.MeleeDpsA, Slots));
                    CastOn(FellHealer, FirstAlive(FirstNonTank, (int)PartyRole.MeleeDpsA));
                    CastOn(FellTank, Living((int)tank) ?? Living(1 - (int)tank));
                });
            }
        }

        foreach (var orchestra in UmadP5FullTimeline.MaddeningOrchestras)
            if (orchestra.Cast >= start)
                ScheduleOrchestra(orchestra);
    }

    private void ScheduleOrchestra(UmadP5FullTimeline.Orchestra orchestra)
    {
        var flare = (int)orchestra.FlareTank;
        var holy = (int)orchestra.HolyTank;
        var first = 0;
        Move(orchestra.Cast, orchestra.Spread, static () => OrchestraSpread);
        At(orchestra.Cast, () =>
        {
            // The sim has no live threat table. Follow the logged tank ownership and swap.
            boss.SetTarget(party.Get(flare), follow: false);
            boss.Cast(OrchestraCast);
        });
        At(orchestra.Spread, () =>
        {
            first = PickInitialSpreads(orchestra.FlareTank);
            CastBaits(first);
            CastOn(OrchestraTankSpread, Living(flare));
            CastOn(OrchestraTankSpread, Living(holy));
        });
        At(orchestra.Debuffs, () =>
        {
            Living(flare)?.AddStatus(SurpriseFlare, 6f);
            Living(holy)?.AddStatus(SurpriseHoly, 6f);
        });
        Move(orchestra.Spread + 0.15f, orchestra.Bait, () => BaitPositions(first));
        At(orchestra.Reprise, () => boss.Cast(OrchestraReprise));
        At(orchestra.Bait, () =>
        {
            CastBaits(ClosestBaits());
            CastOn(OrchestraTankStack, Living(holy));
            boss.SetTarget(party.Get(holy), follow: false);
        });
        Move(orchestra.Bait + 0.15f, orchestra.Resolve, () => FinalPositions(flare, holy));
        At(orchestra.Resolve, () =>
        {
            var holyTarget = Living(holy);
            if (holyTarget is not null && party.IsBotDriven(holyTarget))
                party.GiveInvuln(orchestra.HolyTank, 1f);
            CastOn(OrchestraFinalFlare, Living(flare));
            CastOn(OrchestraFinalHoly, holyTarget);
        });
    }

    private int PickInitialSpreads(PartyRole flareTank)
    {
        Span<int> candidates = stackalloc int[Slots - FirstNonTank];
        var count = 0;
        for (var slot = FirstNonTank; slot < Slots; ++slot)
            if (Living(slot) is not null)
                candidates[count++] = slot;

        var rng = world.Stream(flareTank == PartyRole.OffTank ? "umad-p5-orchestra-i" : "umad-p5-orchestra-ii");
        var selected = 0;
        for (var i = 0; i < 3 && count > 0; ++i)
        {
            var pick = rng.Next(count);
            selected |= 1 << candidates[pick];
            candidates[pick] = candidates[--count];
        }
        return selected;
    }

    private int ClosestBaits()
    {
        Span<Vector2> positions = stackalloc Vector2[Slots];
        var alive = 0;
        for (var slot = FirstNonTank; slot < Slots; ++slot)
        {
            if (Living(slot) is not { } member) continue;
            positions[slot] = new(member.Position.X, member.Position.Z);
            alive |= 1 << slot;
        }
        return UmadP5FullTimeline.ClosestOrchestraBaits(positions, alive, new(boss.Position.X, boss.Position.Z));
    }

    private void CastBaits(int slots)
    {
        for (var slot = FirstNonTank; slot < Slots; ++slot)
            if ((slots & (1 << slot)) != 0)
                CastOn(OrchestraHolyBait, Living(slot));
    }

    private static IAiMove BaitPositions(int first)
    {
        var spots = new Vector2?[Slots];
        spots[0] = new(-0.5f, -8.5f);
        spots[1] = new(0.5f, -8.5f);
        for (var slot = FirstNonTank; slot < Slots; ++slot)
            spots[slot] = SpreadSpots[slot] * (((first & (1 << slot)) == 0) ? 0.75f : 1.35f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private static IAiMove FinalPositions(int flare, int holy)
    {
        // 19y stays inside the arena. Non-tanks run past the flare's 25y radius.
        Vector2?[] spots = [null, null, new(-3f, 11f), new(3f, 11f),
            new(-1f, 13f), new(1f, 13f), new(-4f, 10f), new(4f, 10f)];
        spots[flare] = new(0f, -19f);
        spots[holy] = new(0f, -8.5f);
        return AiMove.Create(spots).NaturalOrder();
    }

    private void Move(float at, float arrive, Func<IAiMove> positions)
    {
        var delay = MathF.Max(0f, origin + at - world.Events.Time);
        ai?.Move(delay, positions, jitter: 0f, arrivalTime: origin + arrive - world.Events.Time);
    }

    private SimCharacter? FirstAlive(int from, int end)
    {
        for (var slot = from; slot < end; ++slot)
            if (Living(slot) is { } member)
                return member;
        return null;
    }

    private SimCharacter? Living(int slot) =>
        party.Get(slot) is { } member && member.IsAlive() ? member : null;

    private void CastOn(EnemyAction action, SimCharacter? target)
    {
        if (target is not null) boss.CastFromHelper(action, target);
    }

    private void At(float at, Action callback)
    {
        if (at >= start) world.Events.AddAt(origin + at, callback);
    }
}
