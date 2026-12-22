using System.Numerics;

namespace AnoMech.Scenarios.Uwu.UltimatePredation;

internal static class UltimaLandslide
{
    // MT 在北側拉至 9.5y 停距。半寬 3y、相隔 45° 的三條線之間，舊點 (±4.5,-17.5)
    // 到斜線只剩約 0.18y 餘裕，誘導與走位抖動足以吃招。仍選靠 Titan 的一側。
    internal static Vector2 Dodge(float titanX) => new(titanX > 0 ? 3.9f : -3.9f, -18f);
}
