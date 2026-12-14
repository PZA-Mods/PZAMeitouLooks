// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// "Meitou look": named sets of MEITOU'S OWN picture settings laid over the player's values through ModContext.Graphics (Meitou 0.25.0+).
// Nothing is written into Meitou's settings or saved file: Off releases what we held and the player's own values return immediately.
namespace PZA.Looks.Meitou;

public sealed record MeitouLook(string Name, (string Key, float Value)[] Values);

public static class MeitouLooks
{
    // All 24 Meitou 0.25.0 GraphicsOverrides keys (subset used by PZA presets)
    public const string ToneMap = "Tone map (0 = game)",
        ToneMapSwitch = "Meitou: Tone map and grade",
        HybridAces = "Hybrid tone map: ACES share",
        Grading = "Grading (0 = game)",
        HeatHaze = "Heat haze strength (1 = game)",
        Bloom = "Meitou: Bloom",
        BloomStrength = "Bloom strength (0 = game)",
        Dof = "Meitou: Depth of field",
        DofAperture = "Depth of field aperture (f-number)",
        Vignette = "Meitou: Vignette",
        VignetteStrength = "Vignette strength",
        Grain = "Meitou: Film grain",
        GrainStrength = "Film grain strength",
        NightGrade = "Meitou: Night grading",
        NightGradeStrength = "Night grading strength (0 = game)",
        Shafts = "Light shafts strength",
        ShaftsAir = "Light shafts air (0 = none)",
        ShaftsAirDawn = "Light shafts air at dawn and dusk (x)",
        ShaftsQuality = "Light shafts quality",
        Gtao = "Ambient occlusion quality (GTAO)",
        Exposure = "Adaptive exposure strength (max x)",
        StrategyCameraFx = "Meitou: Camera effects in the strategy camera";

    /// <summary>Tone map slider values (Meitou's ToneMapOperator): 1 shoulder, 2 ACES, 3 hybrid (clamp + ACES).</summary>
    public const float Shoulder = 1, Aces = 2, Hybrid = 3;

    public static readonly MeitouLook[] All =
    [
        // Stylised looks (anime, outline, comic, painted): Meitou's lens effects & heat haze off so they never fight crisp lines/grids
        new("PZA Meitou - Clean", [(Vignette, 0), (Grain, 0), (Dof, 0), (HeatHaze, 0)]),
        // 0.8.0: Retro / flat cel & pixel art: Clean + GTAO off (avoids dark modern AO muddying flat retro/PS1/pixel shading)
        new("PZA Meitou - Retro", [(Vignette, 0), (Grain, 0), (Dof, 0), (HeatHaze, 0), (Gtao, 0)]),
        // Photographic: grade, subtle bloom, soft vignette, fine grain, warm dawn/dusk shafts without midday wash
        new("PZA Meitou - Realistic", [(ToneMapSwitch, 1), (Grading, 1), (Bloom, 1), (BloomStrength, 0.04f), (Dof, 0),
            (Vignette, 1), (VignetteStrength, 0.15f), (Grain, 1), (GrainStrength, 0.05f),
            (Shafts, 0.3f), (ShaftsAir, 0.25f), (ShaftsAirDawn, 1.5f)]),
        // Film camera: ACES, bloom, shallow DOF, stronger vignette/grain, warm shafts, camera FX active in strategy view
        new("PZA Meitou - Cinematic", [(ToneMapSwitch, 1), (ToneMap, Aces), (Grading, 1), (Bloom, 1), (BloomStrength, 0.06f),
            (Dof, 1), (DofAperture, 4f), (Vignette, 1), (VignetteStrength, 0.35f), (Grain, 1), (GrainStrength, 0.15f),
            (Shafts, 0.35f), (ShaftsAir, 0.3f), (ShaftsAirDawn, 1.6f), (StrategyCameraFx, 1)]),
        // Vintage print: ACES, heavier grain and vignette (pairs with Film Noir and VHS)
        new("PZA Meitou - Film", [(ToneMapSwitch, 1), (ToneMap, Aces), (Grading, 1), (Bloom, 1), (BloomStrength, 0.08f), (Dof, 0),
            (Vignette, 1), (VignetteStrength, 0.5f), (Grain, 1), (GrainStrength, 0.4f)]),
        // 0.8.0: Night / moody looks: tuned night grading + gentle bloom + clean air (pairs with Pixel 1 Night, Desert Night, Noir)
        new("PZA Meitou - Night", [(ToneMapSwitch, 1), (ToneMap, Hybrid), (HybridAces, 0.6f), (NightGrade, 1), (NightGradeStrength, 1.2f),
            (Bloom, 1), (BloomStrength, 0.05f), (Vignette, 1), (VignetteStrength, 0.25f), (HeatHaze, 0)]),
    ];

    public static readonly string[] Names = [Looks.Off, .. All.Select(l => l.Name)];

    public static MeitouLook? Find(string? name) => All.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.Ordinal));

    static readonly Dictionary<string, float> s_held = new(StringComparer.Ordinal);
    static readonly HashSet<string> s_skipped = new(StringComparer.Ordinal);
    static IReadOnlyCollection<string>? s_keys;

    public static void Keys(IReadOnlyCollection<string>? keys) { s_keys = keys; s_held.Clear(); }
    public static IReadOnlyDictionary<string, float> Held => s_held;

    public static Dictionary<string, float> Plan(string? choice)
    {
        var want = new Dictionary<string, float>(StringComparer.Ordinal);
        if (Find(choice) is not { } look) return want;
        foreach (var (key, value) in look.Values)
        {
            if (!float.IsFinite(value)) continue;
            if (s_keys is not null && !s_keys.Contains(key))
            {
                if (s_skipped.Add(key)) Log.Line($"meitou look: this Meitou has no '{key}' to set: skipped");
                continue;
            }
            want[key] = value;
        }
        return want;
    }

    public static void Sync(LooksSettings s, MeitouLetterbox.Door door)
    {
        var want = Plan(PixelPass.Bypass ? Looks.Off : s.MeitouLook);
        bool changed = false;
        foreach (var key in s_held.Keys.Where(k => !want.ContainsKey(k)).ToList())
        {
            door.Release(key);
            s_held.Remove(key);
            changed = true;
        }
        foreach (var (key, value) in want)
        {
            if (s_held.TryGetValue(key, out float had) && had == value) continue;
            if (door.Override(key, value)) s_held[key] = value;
            else Log.Line($"meitou look: Meitou refused '{key}' = {value}");
            changed = true;
        }
        if (changed)
            Log.Line(want.Count == 0 ? "meitou look: Off: Meitou's picture settings are the player's own again"
                : $"meitou look: '{s.MeitouLook}' laid over Meitou's settings ({want.Count} values)");
    }
}
