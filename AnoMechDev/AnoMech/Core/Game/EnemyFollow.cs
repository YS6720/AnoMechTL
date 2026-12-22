using System.Numerics;

namespace AnoMech.Core.Game;

internal static class EnemyFollow
{
    // 台服不編入 Umad 場景，兩版共用的追蹤資料放在這裡。
    internal const uint ChaosP3 = 19508;
    internal const uint Exdeath = 19509;

    // t1363 靜止坦克、同一普攻目標的停步中位數：8.520 / 6.303，扣王圈 6 / 3.8 與坦圈 0.5。
    internal static float Range(uint baseId, float enemyRadius, float tankRadius) =>
        enemyRadius + tankRadius + (baseId is ChaosP3 or Exdeath ? 2f : 3f);

    // 只在圈外呼叫；目標是近側邊界，不是坦克中心，低幀率也不會穿過停步圈。
    internal static Vector2 Destination(Vector2 from, Vector2 tank, float range) =>
        tank + Vector2.Normalize(from - tank) * range;
}
