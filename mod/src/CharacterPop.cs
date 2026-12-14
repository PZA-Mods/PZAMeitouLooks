// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// Character-aware cel material stylization via Meitou 0.25.0's ModContext.CharacterSurface + surface.glsl.
using Meitou.Game.Rendering.Characters;
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public static class CharacterPop
{
    static bool s_bound;

    public static bool Active => s_bound;

    /// <summary>Whether a character surface should receive our cel-material pop (pure helper for check &amp; fuzz).</summary>
    public static bool ShouldApply(LooksSettings s, bool bypass, CharacterSurfaceAsk? ask = null) =>
        !bypass && s.ToonOn && s.ToonCharPop;

    /// <summary>Binds directly to Meitou 0.25.0's ModContext.CharacterSurface.</summary>
    public static bool Bind(ModContext context)
    {
        s_bound = false;
        var cs = context.CharacterSurface;
        if (cs is null)
        {
            Log.Line("character surface: ModContext.CharacterSurface is null; Character cel pop stays off");
            return false;
        }
        cs.Mark(ask => ShouldApply(PixelPass.Settings, PixelPass.Bypass, ask), overlay: true);
        s_bound = true;
        Log.Line("character surface: bound to ModContext.CharacterSurface (surface.glsl active when Toon + Character cel pop are on)");
        return true;
    }
}
