// PZA's Post-FX for Meitou (0.9.2). Author: PZA. Licence: GPLv3 or later.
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
        MarkParts(cs);
        s_bound = true;
        Log.Line("character surface: bound to ModContext.CharacterSurface (surface.glsl active when Toon + Character cel pop are on)");
        return true;
    }

    /// <summary>
    /// Marks the parts the cel pop runs on, as ordinary solid parts. Never pass <c>overlay: true</c> (0.8.0 to 0.9.1 did; MeitouClient #4165): it does not
    /// mean "apply our colours on top", it says the part is a thin mesh laid over another (a bruise). Meitou draws those in the blended pass alone, which
    /// writes no depth: worn limbs and clothes lost their shadow, hover outline and portrait, and a garment's far layers were painted over its near ones
    /// (a hole at the stomach).
    /// </summary>
    public static void MarkParts(CharacterSurface surface) =>
        surface.Mark(ask => ShouldApply(PixelPass.Settings, PixelPass.Bypass, ask));
}
