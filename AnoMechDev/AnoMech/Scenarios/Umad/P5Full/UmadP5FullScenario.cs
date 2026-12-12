using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5Flood;
using Dalamud.Bindings.ImGui;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P5Full;

public sealed class UmadP5FullScenario : IProgressScenario
{
    private sealed class SegmentStrats : IScenarioAi
    {
        public string Name => "各分段預設打法";
    }

    private static readonly IReadOnlyList<IScenarioAi> Strats = [new SegmentStrats()];
    private static readonly IReadOnlyList<ScenarioProgress> Starts = BuildProgresses();

    private readonly UmadP5FloodScenario flood = new();
    private readonly UmadP5CelestriadScenario celestriad = new();
    private readonly UmadP5ExaflaresScenario exaflares = new();
    private readonly UmadP5ForsakenNull forsaken = new();
    private bool celestriadStarted;
    private bool exaflaresStarted;

    public string Name => "Full P5";
    public string MenuName => "完整時間軸";
    public IPhase Phase => UmadZone.P5;
    public IReadOnlyList<IScenarioAi> AiStrats => Strats;
    public IReadOnlyList<ScenarioProgress> Progresses => Starts;
    public bool HasSettings => true;

    public void DrawSettings()
    {
        ImGui.TextWrapped("包含 Ultima Repeater、Fell Forces、Maddening Orchestra 的傷害與站位判定。");
        ImGui.TextWrapped("可從開場或四個分段開始。Forsaken Null 依實戰讀條，在該場擊殺時刻結束。");
    }

    public void Run(SimWorld world, int? selectedAi) => Run(world, selectedAi, "full");

    public void Run(SimWorld world, int? selectedAi, string progressKey)
    {
        var cuts = UmadP5FullTimeline.From(progressKey);
        var start = cuts[0];
        var origin = world.Events.Time - start.At;
        var opening = start.Part == UmadP5FullTimeline.Part.Opening;
        celestriadStarted = false;
        exaflaresStarted = false;
        SimEnemy? kefka = null;

        // Game positions the player and clears leftover statuses after Run; apply the cut on the first tick.
        world.Events.AddAt(origin + start.At, () =>
        {
            kefka = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId.KefkaP5, BNpcNameId.Kefka, Level: 100, Targetable: !opening,
                EnemyList: opening ? EnemyListMode.Manual : EnemyListMode.Always,
                Visibility: SpawnVisibility.Visible,
                LayoutId: BNpcLayoutId.KefkaP5, Placement: new Placement(Vector3.Zero, start.BossRotation),
                HitboxRadius: Geometry.KefkaP5HitboxRadius));
            if (kefka is null)
            {
                world.FailScenario("無法生成 P5 Kefka");
                return;
            }

            for (var slot = 0; slot < start.Party.Length; ++slot)
            {
                var pose = start.Party[slot];
                world.Party.Get(slot)?.SetPosition(new Placement(pose.Position, pose.Rotation));
            }
            foreach (var status in start.Statuses)
                world.Party.Get(status.Slot)?.AddStatus(status.Id, status.Remaining);

            if (opening)
            {
                var boss = kefka;
                world.Events.AddAt(origin + UmadP5FullTimeline.OpeningTargetable, () =>
                {
                    boss.SetTargetable(true);
                    boss.SetVisibleInEnemyList(true);
                });
                world.Map.DirectorUpdate(0x80000027U, 0x22U, 0x2U, 0x1BDBU, boss.EntityId);
            }

            new UmadP5FullMechanics(world, kefka, origin, start.At, selectedAi.HasValue).Schedule();
        });

        foreach (var cut in cuts)
        {
            if (cut.Part == UmadP5FullTimeline.Part.Opening) continue;
            world.Events.AddAt(origin + cut.At, () =>
            {
                if (kefka is not { } boss) return;
                switch (cut.Part)
                {
                    case UmadP5FullTimeline.Part.Flood:
                        flood.Schedule(world, selectedAi, boss);
                        break;
                    case UmadP5FullTimeline.Part.Celestriad:
                        celestriad.Schedule(world, selectedAi, boss);
                        celestriadStarted = true;
                        break;
                    case UmadP5FullTimeline.Part.Exaflares:
                        exaflares.Schedule(world, selectedAi, boss);
                        exaflaresStarted = true;
                        break;
                    case UmadP5FullTimeline.Part.Forsaken:
                        forsaken.Schedule(world, selectedAi.HasValue, boss);
                        break;
                }
            });
        }

        // This pull killed before the 26s cast resolved. Don't simulate an unobserved enrage hit.
        world.Events.AddAt(origin + UmadP5FullTimeline.Enrage,
            () => kefka?.Cast(UmadP5ForsakenNull.Constants.ActionId.ForsakenNull));
        world.Events.AddAt(origin + UmadP5FullTimeline.End, () =>
        {
            kefka?.Despawn();
            world.CompleteScenario();
        });
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (celestriadStarted)
            celestriad.OnActionResolved(resolved);
    }

    public void Tick(float delta, float elapsed)
    {
        if (exaflaresStarted)
            exaflares.Tick(delta, elapsed);
    }

    private static ScenarioProgress[] BuildProgresses()
    {
        var starts = UmadP5FullTimeline.Starts;
        var progresses = new ScenarioProgress[starts.Length];
        for (var i = 0; i < starts.Length; ++i)
            progresses[i] = new ScenarioProgress(starts[i].Key, starts[i].Label);
        return progresses;
    }
}
