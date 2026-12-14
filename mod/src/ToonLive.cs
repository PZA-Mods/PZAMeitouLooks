// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// PZA Toon LIVE on Meitou 0.25.0+'s ModContext.Lighting (LightingHook): direct typed calls, zero reflection, zero restart.
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public static class ToonLive
{
    /// <summary>The hook's switch and parameter setter (the offline check and the fuzzer pass their own).</summary>
    public sealed record Door(Action<bool> Enable, Func<string, float, bool> Set);

    /// <summary>The PARAM_ names toon.glsl reads, in meitou.json's order.</summary>
    public static readonly string[] Params = ["strength", "auto", "lightref", "shadow_edge", "high_edge", "soft", "lv_shadow", "lv_mid",
        "lv_lit", "tint_r", "tint_g", "tint_b", "tint_amount", "rim", "rim_r", "rim_g", "rim_b", "saturation"];

    static Door? s_door;
    static readonly Dictionary<string, float> s_sent = new(StringComparer.Ordinal);
    static bool? s_enabled;

    public static bool Active => s_door is not null;
    public static IReadOnlyDictionary<string, float> Sent => s_sent;
    public static bool? Enabled => s_enabled;

    /// <summary>Binds directly to Meitou 0.25.0's ModContext.Lighting.</summary>
    public static bool Bind(ModContext context)
    {
        s_door = null;
        s_sent.Clear();
        s_enabled = null;
        var hook = context.Lighting;
        if (hook is null)
        {
            Log.Line("toon: ModContext.Lighting is null; Toon stays off");
            return false;
        }
        s_door = new(on => hook.Enabled = on, hook.Set);
        return true;
    }

    /// <summary>The offline check's / fuzzer's door (null = none).</summary>
    public static void Use(Door? door) { s_door = door; s_sent.Clear(); s_enabled = null; }

    /// <summary>The values a Toon asks the hook for: every PARAM_, finite. Null Toon: nothing (the hook is switched off).</summary>
    public static Dictionary<string, float> Plan(ToonLook? t)
    {
        var p = new Dictionary<string, float>(StringComparer.Ordinal);
        if (t is null) return p;
        static float B(float v) => float.IsFinite(v) ? v : 0f;
        float[] values = [B(t.Strength), t.AutoLight ? 1 : 0, B(t.LightRef), B(t.ShadowEdge), B(t.HighlightEdge), Math.Max(B(t.Softness), 0.0005f),
            B(t.ShadowLevel), B(t.MidLevel), B(t.LitLevel), B(t.TintR), B(t.TintG), B(t.TintB), B(t.TintAmount), B(t.Rim),
            B(t.RimR), B(t.RimG), B(t.RimB), B(t.Saturation)];
        for (int i = 0; i < Params.Length; i++) p[Params[i]] = values[i];
        return p;
    }

    /// <summary>Lays the chosen Toon on the hook: changed parameters first, then Enabled. Respects PixelPass.Bypass.</summary>
    public static void Sync(LooksSettings s)
    {
        if (s_door is not { } door) return;
        var toon = PixelPass.Bypass ? null : LookValues.Toon(s);
        var want = Plan(toon);
        int changed = 0;
        foreach (var (name, v) in want)
        {
            if (s_sent.TryGetValue(name, out float had) && had == v) continue;
            if (door.Set(name, v)) { s_sent[name] = v; changed++; }
            else Log.Line($"toon: Meitou refused PARAM_{name} = {v}");
        }
        bool on = toon is not null;
        if (s_enabled != on)
        {
            door.Enable(on);
            s_enabled = on;
            Log.Line(on ? $"toon: '{toon!.Name}' on, live on ModContext.Lighting ({changed} values)" : "toon: Off (ModContext.Lighting switched off)");
        }
        else if (on && changed > 0) Log.Line($"toon: '{toon!.Name}' updated live ({changed} values)");
    }
}

/// <summary>toon.glsl's banding level in C# (used by the offline check and fuzz harness).</summary>
public static class ToonMath
{
    static double Smooth(double e0, double e1, double x)
    {
        double k = Math.Clamp((x - e0) / (e1 - e0), 0, 1);
        return k * k * (3 - 2 * k);
    }

    static double B(float v) => float.IsFinite(v) ? v : 0;

    public static double Level(ToonLook t, double share)
    {
        double s = Math.Max(B(t.Softness), 0.0005);
        double x = Math.Clamp(double.IsFinite(share) ? share : 0, 0, 1.5);
        double se = B(t.ShadowEdge), he = B(t.HighlightEdge), sl = B(t.ShadowLevel), ml = B(t.MidLevel), ll = B(t.LitLevel);
        double level = sl + (ml - sl) * Smooth(se - s, se + s, x);
        level += (ll - level) * Smooth(he - s, he + s, x);
        return level / Math.Max(ll, 1e-3);
    }
}
