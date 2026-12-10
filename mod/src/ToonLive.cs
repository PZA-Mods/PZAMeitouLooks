// PZA's Post-FX for Meitou. Author: PZA. Licence: GPLv3 or later.
// 0.7.6: PZA Toon LIVE on Meitou's lighting hooks (Meitou 0.24.1+; MeitouClient docs/modding.md "Lighting hooks"). meitou.json's
// "lighting" puts toon.glsl into kenshiLight at the game's start; ModContext.Lighting (a LightingHook) then switches it (Enabled) and sets
// its PARAM_s from any thread, drawn from the next frame with no recompile. So Toon turns on, off and changes while the game runs. On an
// older Meitou there is no context.Lighting (the key is ignored): ToonPatch's compile-time rewrite runs instead and a change needs a restart.
// Found by reflection (the mod builds against 0.20.1): a later Meitou that renames a member drops back to the rewrite, with a log line.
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

    /// <summary>True when Toon runs on Meitou's hook (a change applies at once).</summary>
    public static bool Active => s_door is not null;

    /// <summary>ModContext.Lighting, when this Meitou has it and installed our hook; false: use the rewrite.</summary>
    public static bool Bind(object? context)
    {
        s_door = null;
        s_sent.Clear();
        s_enabled = null;
        try
        {
            var hook = context?.GetType().GetProperty("Lighting")?.GetValue(context);
            if (hook is null) return false;
            var t = hook.GetType();
            var enabled = t.GetProperty("Enabled");
            var set = t.GetMethods().FirstOrDefault(m => m.Name == "Set" && m.GetParameters() is { Length: 2 } p
                && p[0].ParameterType == typeof(string) && (p[1].ParameterType == typeof(float) || p[1].ParameterType == typeof(double)));
            if (enabled is null || !enabled.CanWrite || set is null)
            {
                Log.Line("toon: this Meitou's lighting hook has no Enabled / Set(name, value) we know: the start-time rewrite is used");
                return false;
            }
            bool asDouble = set.GetParameters()[1].ParameterType == typeof(double);
            s_door = new(on => enabled.SetValue(hook, on), (name, v) =>
            {
                object? r = set.Invoke(hook, [name, asDouble ? (object)(double)v : v]);
                return r is not bool b || b;
            });
            return true;
        }
        catch (Exception e)
        {
            Log.Line($"toon: the lighting hook could not be bound ({e.GetType().Name}: {e.Message}): the start-time rewrite is used");
            s_door = null;
            return false;
        }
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

    /// <summary>What was last sent (the check and the fuzzer read it).</summary>
    public static IReadOnlyDictionary<string, float> Sent => s_sent;
    public static bool? Enabled => s_enabled;

    /// <summary>Lays the chosen Toon on the hook: the changed parameters first, then the switch (on while a Toon is picked).</summary>
    public static void Sync(LooksSettings s)
    {
        if (s_door is not { } door) return;
        var toon = LookValues.Toon(s);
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
            Log.Line(on ? $"toon: '{toon!.Name}' on, live on Meitou's lighting hook ({changed} values)" : "toon: Off (Meitou's lighting hook switched off)");
        }
        else if (on && changed > 0) Log.Line($"toon: '{toon!.Name}' updated live ({changed} values)");
    }
}
