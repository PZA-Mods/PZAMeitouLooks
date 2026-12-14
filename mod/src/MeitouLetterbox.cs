// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// Direct ModContext.Graphics bridge (Meitou 0.25.0+): drives Meitou's own Letterbox and MeitouLooks overrides with zero reflection.
// Nothing is saved into Meitou's settings or presets: Off releases what we held and the player's own settings return immediately.
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public static class MeitouLetterbox
{
    public const string SwitchKey = "Meitou: Letterbox", AspectKey = "Letterbox aspect";
    public const float MinAspect = 1.33f, MaxAspect = 2.76f;

    /// <summary>How the calls reach Meitou: Override(key, value) / Release(key). The offline check and the fuzzer pass their own.</summary>
    public sealed record Door(Func<string, float, bool> Override, Func<string, bool> Release);

    static Door? s_door;
    static (bool On, float Aspect)? s_held;
    static bool s_softLogged;

    public static bool Active => s_door is not null;

    public static (bool On, float Aspect)? Plan(LetterboxLook? look)
    {
        if (look is null) return null;
        float a = float.IsFinite(look.Aspect) ? look.Aspect : 2.39f;
        return (true, MathF.Round(Math.Clamp(a, MinAspect, MaxAspect) * 100) / 100);
    }

    /// <summary>Binds directly to Meitou 0.25.0's ModContext.Graphics.</summary>
    public static bool Bind(ModContext context)
    {
        s_door = null;
        s_held = null;
        var g = context.Graphics;
        if (g is null)
        {
            Log.Line("graphics: ModContext.Graphics is null; Meitou look & Letterbox overrides stay off");
            return false;
        }
        MeitouLooks.Keys(g.Settings);
        return Use(new Door(g.Override, g.Release),
            $"graphics: bound directly to ModContext.Graphics ({g.Settings.Count} override keys; Letterbox + Meitou looks active)");
    }

    /// <summary>Uses a door (Bind's, or the offline check's / fuzzer's own). Null: unbind.</summary>
    public static bool Use(Door? door, string? line = null)
    {
        s_door = door;
        s_held = null;
        if (door is null) MeitouLooks.Keys(null);
        if (line is not null) Log.Line(line);
        return door is not null;
    }

    /// <summary>Lays our Letterbox &amp; Meitou look over Meitou's (or releases them) when changed. Respects PixelPass.Bypass.</summary>
    public static (bool On, float Aspect)? Sync(LooksSettings s)
    {
        if (s_door is not { } door) return null;
        try { MeitouLooks.Sync(s, door); }
        catch (Exception e) { Log.Line("meitou look: failed (" + e.GetType().Name + ": " + e.Message + ")"); }
        var look = PixelPass.Bypass ? null : LookValues.Letterbox(s);
        var want = Plan(look);
        if (want == s_held) return s_held;
        try
        {
            if (want is { } w)
            {
                bool ok = door.Override(SwitchKey, 1f) & door.Override(AspectKey, w.Aspect);
                Log.Line($"letterbox: Meitou's Letterbox on at {w.Aspect:0.00}:1 for '{look!.Name}'" + (ok ? "" : " (Meitou refused a value)"));
                if (look.Softness > 0 && !s_softLogged)
                {
                    s_softLogged = true;
                    Log.Line("letterbox: Meitou's bars are crisp and solid (Soft draws 2.39:1 bars)");
                }
            }
            else
            {
                door.Release(SwitchKey);
                door.Release(AspectKey);
                Log.Line("letterbox: Off: Meitou's Letterbox is the player's own setting again");
            }
            s_held = want;
        }
        catch (Exception e)
        {
            Log.Line("letterbox: driving Meitou's Letterbox failed (" + e.GetType().Name + ": " + e.Message + ")");
        }
        return s_held;
    }
}
