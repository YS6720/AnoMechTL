using AnoMech.Multiplayer;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Umad.P3BlackHole;

// 我方：P3 兩坦各拉哪隻王。存在插件設定檔，Black Hole 與 Limit Cut 的場景設定畫的是同一個值；下次起跑生效。
internal static class UmadP3TankSetting
{
    public static P3TankAssignment Current => P3TankPlanning.FromSaved(Plugin.Config.UmadP3TankAssignment);

    public static void Draw()
    {
        ImGui.Separator();
        // 成員端不建場景狀態，只有房主的值會用到。
        var mpGuest = Plugin.GameInstance?.Multiplayer?.Session is { IsHost: false, Phase: not (MultiplayerPhase.Connecting or MultiplayerPhase.Closed) };
        ImGui.TextUnformatted("P3 坦克分配（Limit Cut／Black Hole 共用）：");
        ImGui.BeginDisabled(mpGuest);
        DrawOption("自動（照所選攻略）##p3tanks", P3TankAssignment.Auto, mpGuest);
        DrawOption("MT 拉卡奧斯、ST 拉艾克斯迪斯##p3tanks", P3TankAssignment.MtChaos, mpGuest);
        DrawOption("MT 拉艾克斯迪斯、ST 拉卡奧斯##p3tanks", P3TankAssignment.MtExdeath, mpGuest);
        ImGui.EndDisabled();
    }

    private static void DrawOption(string label, P3TankAssignment option, bool mpGuest)
    {
        if (ImGui.RadioButton(label, Current == option))
        {
            Plugin.Config.UmadP3TankAssignment = (int)option;
            Plugin.Config.Save();
        }
        if (mpGuest && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("多人時只採用房主的設定。");
    }
}
