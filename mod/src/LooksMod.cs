// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// Code mod entry (meitou.json "entry") for Meitou >=0.25.0:
//   - Settings in Settings > Graphics > Post-FX (GraphicsTab.PostFx) + native Look Presets (Look = true) + Action button for Presets window
//   - Official ModContext.AddPostPass two-stage pipeline (PostStage.Scene + PostStage.Picture, guaranteed surface normals, zero Harmony)
//   - Direct ModContext.Graphics overrides (Letterbox + expanded MeitouLooks)
//   - Direct ModContext.Lighting live Toon + ModContext.CharacterSurface cel pop
//   - Official ModContext.AddWindow Presets Manager + ModContext.AddConsoleCommand("postfx", ...)
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Meitou.Localisation;
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public sealed class LooksMod : IMod
{
    public void Initialize(ModContext context)
    {
        Log.Sink = context.Log;
        LooksApi.Group = context.AddSettings(PixelPass.Settings);   // Meitou applies saved values before this returns

        if (IsTestRun()) Log.Line("test run (PZA_LOOKS_* set): settings changed in this run are not kept");
        else
        {
            foreach (var line in SettingsKeep.Attach(LooksApi.Group, context.Folder))
                Log.Line(line);
        }

        SafeStart.Folder(context.Folder);
        SafeStart.Check(PixelPass.Settings, LooksApi.Group);
        foreach (var line in Strings.Init(context.Folder, Loc.Language?.Code ?? "en", PixelPass.Settings.Language))
            Log.Line(line);
        int userLuts = LutLibrary.ScanFolder(context.Folder);
        if (userLuts > 0) Log.Line($"lut: found {userLuts} custom .png LUT(s) in luts\\");
        LookValues.Hook(LooksApi.Group, PixelPass.Settings);
        TestOverrides();

        // Direct ModContext.Graphics (Letterbox + MeitouLooks)
        MeitouLetterbox.Bind(context);
        MeitouLetterbox.Sync(PixelPass.Settings);

        // Direct ModContext.Lighting (live Toon) + ModContext.CharacterSurface (character cel pop)
        if (ToonLive.Bind(context))
        {
            Log.Line("toon: bound to ModContext.Lighting (live, no restart)");
            ToonLive.Sync(PixelPass.Settings);
        }
        CharacterPop.Bind(context);

        // Official PostPass pipeline (3 Scene + 15 Picture passes)
        Log.Line(PixelPass.Register(context));

        // Keep PostPass.Enabled, ModContext.Graphics, and ModContext.Lighting in sync on every setting change
        if (LooksApi.Group is { } grp)
        {
            grp.Changed += _ =>
            {
                LooksApi.RefreshHolds();
            };
        }

        string version = typeof(LooksMod).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";
        int plus = version.IndexOf('+');
        if (plus >= 0) version = version[..plus];
        ConsoleCommands.Version = version;

        // Native Quick-Panel (Meitou UI HUD pill + floating panel) + classic Presets Manager + debug menu + dev console
        PresetsWindow.Setup(context);
        QuickPanel.Setup(context);
        context.AddDebugCommand(Strings.T("dbg.quickpanel"), _ => { QuickPanel.OpenSmart(); return Strings.T("dbg.quickpanel.ok"); });
        context.AddDebugCommand(Strings.T("dbg.presets"), _ => { PresetsWindow.Open(); return Strings.T("dbg.presets.ok"); });
        ConsoleCommands.Register(context);

        Log.Line($"{version} for Meitou (>=0.33.0), by PZA: look '{PixelPass.Settings.Look}', LUT '{PixelPass.Settings.Lut}', Tilt-Shift '{PixelPass.Settings.TiltShift}', "
            + $"Fisheye '{PixelPass.Settings.Fisheye}', Outline '{PixelPass.Settings.Outline}', Kuwahara '{PixelPass.Settings.Kuwahara}', "
            + $"N64 '{PixelPass.Settings.N64}', Toon '{PixelPass.Settings.Toon}' (Settings > Graphics > Post-FX)");
    }

    public static bool IsTestRun() => Environment.GetEnvironmentVariables().Keys.Cast<object>()
        .Any(k => k.ToString()!.StartsWith("PZA_LOOKS_", StringComparison.OrdinalIgnoreCase));

    static void TestOverrides()
    {
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_COMBO") is { Length: > 0 } combo)
        {
            if (Combos.Names.Contains(combo, StringComparer.Ordinal) && combo != Looks.Custom)
            {
                PixelPass.Settings.Combo = combo;
                LookValues.ApplyCombo(null, PixelPass.Settings);
            }
            Log.Line($"PZA_LOOKS_COMBO={combo}: combo for this run '{PixelPass.Settings.Combo}'");
        }
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_PRESET") is { Length: > 0 } preset)
        {
            if (RecommendedPresets.Find(preset) is { } rec) PresetStore.Apply(rec, PixelPass.Settings, null);
            Log.Line($"PZA_LOOKS_PRESET={preset}: {(RecommendedPresets.Find(preset) is null ? "not a recommended preset, ignored" : "loaded for this run")}");
        }
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_LOOK") is { Length: > 0 } look)
        {
            if (look == Looks.Off || Looks.Find(look) is not null) PixelPass.Settings.Look = look;
            LookValues.ApplyPreset(null, PixelPass.Settings, nameof(LooksSettings.Look));
            Log.Line($"PZA_LOOKS_LOOK={look}: look for this run '{PixelPass.Settings.Look}'");
        }
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_SPLIT") is { Length: > 0 } split)
        {
            PixelPass.Settings.Split = split == "1";
            Log.Line($"PZA_LOOKS_SPLIT={split}: compare {(PixelPass.Settings.Split ? "on" : "off")} for this run");
        }
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_TILT") is { Length: > 0 } tilt)
        {
            if (tilt == Looks.Off || Tilts.Find(tilt) is not null) PixelPass.Settings.TiltShift = tilt;
            LookValues.ApplyPreset(null, PixelPass.Settings, nameof(LooksSettings.TiltShift));
            Log.Line($"PZA_LOOKS_TILT={tilt}: Tilt-Shift for this run '{PixelPass.Settings.TiltShift}'");
        }
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_FISHEYE") is { Length: > 0 } fish)
        {
            if (fish == Looks.Off || Fisheyes.Find(fish) is not null) PixelPass.Settings.Fisheye = fish;
            LookValues.ApplyPreset(null, PixelPass.Settings, nameof(LooksSettings.Fisheye));
            Log.Line($"PZA_LOOKS_FISHEYE={fish}: Fisheye for this run '{PixelPass.Settings.Fisheye}'");
        }
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_OUTLINE") is { Length: > 0 } outline)
        {
            if (outline == Looks.Off || Outlines.Find(outline) is not null) PixelPass.Settings.Outline = outline;
            LookValues.ApplyPreset(null, PixelPass.Settings, nameof(LooksSettings.Outline));
            Log.Line($"PZA_LOOKS_OUTLINE={outline}: Outline for this run '{PixelPass.Settings.Outline}'");
        }
        foreach (var (env, list, names) in new[] { ("PZA_LOOKS_KUWAHARA", nameof(LooksSettings.Kuwahara), Kuwaharas.Names),
                     ("PZA_LOOKS_N64", nameof(LooksSettings.N64), N64s.Names), ("PZA_LOOKS_TOON", nameof(LooksSettings.Toon), Toons.Names),
                     ("PZA_LOOKS_HALATION", nameof(LooksSettings.Halation), Halations.Names),
                     ("PZA_LOOKS_LUT", nameof(LooksSettings.Lut), Luts.Names),
                     ("PZA_LOOKS_NOIR", nameof(LooksSettings.Noir), Noirs.Names), ("PZA_LOOKS_HALFTONE", nameof(LooksSettings.Halftone), Halftones.Names),
                     ("PZA_LOOKS_SCREEN", nameof(LooksSettings.Screen), Screens.Names) })
        {
            if (Environment.GetEnvironmentVariable(env) is not { Length: > 0 } pick) continue;
            var prop = typeof(LooksSettings).GetProperty(list)!;
            if (names.Contains(pick, StringComparer.Ordinal) && pick != Looks.Custom) prop.SetValue(PixelPass.Settings, pick);
            LookValues.ApplyPreset(null, PixelPass.Settings, list);
            Log.Line($"{env}={pick}: {list} for this run '{prop.GetValue(PixelPass.Settings)}'");
        }
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_SET") is { Length: > 0 } sets)
            foreach (var pair in sets.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                Log.Line($"PZA_LOOKS_SET {pair}: {TestSet(pair)}");
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_OUTLINE_DEBUG") == "1")
        {
            PixelPass.OutlineMask = true;
            Log.Line("PZA_LOOKS_OUTLINE_DEBUG=1: the Outline shows its lines alone (black on white) for this run");
        }
        if (Environment.GetEnvironmentVariable("PZA_LOOKS_TILT_DEBUG") == "1")
        {
            PixelPass.TiltMask = true;
            Log.Line("PZA_LOOKS_TILT_DEBUG=1: Tilt-Shift shows its blur mask (black = sharp) for this run");
        }
    }

    static string TestSet(string pair)
    {
        int eq = pair.IndexOf('=');
        if (eq <= 0) return "ignored (want Key=value)";
        string key = pair[..eq], text = pair[(eq + 1)..];
        var p = typeof(LooksSettings).GetProperty(key);
        if (p is null || !p.CanWrite || LookValues.ListOf(key) is not { } list) return "ignored (no such slider)";
        var inv = CultureInfo.InvariantCulture;
        object? v = p.PropertyType == typeof(float) && float.TryParse(text, NumberStyles.Float, inv, out float f) && float.IsFinite(f) ? f
            : p.PropertyType == typeof(int) && int.TryParse(text, NumberStyles.Integer, inv, out int i) ? i
            : p.PropertyType == typeof(bool) && bool.TryParse(text, out bool b) ? b
            : p.PropertyType == typeof(string) ? text : null;
        if (v is null) return "ignored (not a value for it)";
        p.SetValue(PixelPass.Settings, v);
        var listProp = typeof(LooksSettings).GetProperty(list)!;
        if ((string)listProp.GetValue(PixelPass.Settings)! != Looks.Off) listProp.SetValue(PixelPass.Settings, Looks.Custom);
        return $"set for this run ({list} '{listProp.GetValue(PixelPass.Settings)}')";
    }
}

/// <summary>Keeps settings changed via LooksApi, Presets, or console in <c>pza.looks.settings.json</c> (skipping Action buttons).</summary>
public static class SettingsKeep
{
    public static List<string> Attach(ModSettingsGroup group, string folder)
    {
        var lines = new List<string>();
        string path = Path.Combine(folder, group.ModId + ".settings.json");
        string name = Path.GetFileName(path);
        int applied = 0;
        var refused = new List<string>();
        try
        {
            if (File.Exists(path))
            {
                var saved = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? [];
                foreach (var (key, text) in saved)
                {
                    var s = group.Settings.FirstOrDefault(x => x.Key == key && x.Kind != ModSettingKind.Action);
                    object? v = s is null ? null : Parse(s, text);
                    if (v is null) { refused.Add(key); continue; }
                    if (s!.Text == text) continue;
                    try { s.Set(v); applied++; }
                    catch { refused.Add(key); }
                }
            }
            lines.Add($"settings kept in {name}: {applied} value(s) put back" + (refused.Count > 0 ? $"; ignored {string.Join(", ", refused)}" : ""));
        }
        catch (Exception e)
        {
            lines.Add($"could not read {name} ({e.GetType().Name}: {e.Message}); starting from Meitou's saved settings");
        }
        bool failed = false;
        group.Changed += _ =>
        {
            try
            {
                var all = group.Settings.Where(s => s.Kind != ModSettingKind.Action)
                    .ToDictionary(s => s.Key, s => s.Text, StringComparer.Ordinal);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(tmp, path, overwrite: true);
            }
            catch (Exception e)
            {
                if (failed) return;
                failed = true;
                Log.Line($"could not write {name} ({e.GetType().Name}: {e.Message}); changes are not kept");
            }
        };
        return lines;
    }

    static object? Parse(ModSetting s, string text) => s.Kind switch
    {
        ModSettingKind.Switch => bool.TryParse(text, out bool b) ? b : null,
        ModSettingKind.Slider => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) && double.IsFinite(d) ? d : null,
        ModSettingKind.List => s.Options.Contains(Screens.Current(text)) ? Screens.Current(text) : null,   // 0.8.1: old Screen names
        ModSettingKind.Text => text,
        _ => null,
    };
}

public static class Log
{
    public static Action<string>? Sink;

    public static void Line(string s)
    {
        if (Sink is { } sink) sink(s);
        else System.Diagnostics.Debug.WriteLine("[pza.looks] " + s);
    }
}
