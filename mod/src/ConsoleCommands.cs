// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// Official dev-console commands registered via Meitou 0.25.0's ModContext.AddConsoleCommand("postfx", ...).
using System.Globalization;
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public static class ConsoleCommands
{
    public const string Name = "postfx";
    public const string Usage = "postfx [status | on | off | split [on|off] | preset <name> | lut <name> | luts | share [name] | presets]";
    public const string Help = "Control PZA's Post-FX live: status, master bypass (on/off), compare split, load preset, export share code, or open Presets window.";
    public static string Version = "0.9.4";

    public static void Register(ModContext context)
    {
        string folder = context.Folder;
        context.AddConsoleCommand(Name, Usage, Strings.T("con.help"), ctx => Run(ctx.Arguments, PixelPass.Settings, LooksApi.Group, folder));
    }

    /// <summary>Executes a `postfx` command (pure &amp; testable without a live game host).</summary>
    public static string Run(IReadOnlyList<string> args, LooksSettings s, ModSettingsGroup? group, string modFolder)
    {
        if (args.Count == 0 || string.Equals(args[0], "status", StringComparison.OrdinalIgnoreCase))
            return Status(s);

        string sub = args[0].ToLowerInvariant();
        switch (sub)
        {
            case "off":
                PixelPass.Bypass = true;
                SyncAll(s);
                return Strings.T("con.off");

            case "on":
                PixelPass.Bypass = false;
                SyncAll(s);
                return Strings.T("con.on");

            case "split":
                bool next = args.Count > 1
                    ? args[1].Equals("on", StringComparison.OrdinalIgnoreCase) || args[1] == "1" || args[1].Equals("true", StringComparison.OrdinalIgnoreCase)
                    : !s.Split;
                SetSetting(group, s, nameof(LooksSettings.Split), next);
                return Strings.TF("con.split", Strings.T(s.Split ? "con.state.on" : "con.state.off"));

            case "presets":
                PresetsWindow.Open();
                return Strings.T("con.presets");

            case "share":
            {
                string name = args.Count > 1 ? string.Join(' ', args.Skip(1)) : "Console";
                var data = PresetStore.Capture(name, s, nonDefaultOnly: true);
                return PresetStore.EncodeShareCode(data);
            }

            case "preset":
            {
                if (args.Count < 2) return Strings.T("con.preset.usage");
                string query = string.Join(' ', args.Skip(1)).Trim();
                // Match [PZA] recommended presets with or without prefix (case-insensitive)
                var rec = RecommendedPresets.All.FirstOrDefault(p =>
                    string.Equals(p.Name, query, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(p.Name, RecommendedPresets.Prefix + query, StringComparison.OrdinalIgnoreCase));
                if (rec is not null)
                {
                    PixelPass.Bypass = false;
                    PresetStore.Apply(rec, s, group);
                    SyncAll(s);
                    return Strings.TF("con.preset.rec", rec.Name);
                }
                if (!string.IsNullOrEmpty(modFolder) && PresetStore.Load(modFolder, query, s, group, out string err))
                {
                    PixelPass.Bypass = false;
                    SyncAll(s);
                    return Strings.TF("con.preset.loaded", query);
                }
                string avail = string.Join(", ", RecommendedPresets.All.Select(p => p.Name[RecommendedPresets.Prefix.Length..]));
                return Strings.TF("con.preset.missing", query, avail);
            }

            case "luts":
            {
                var builtIn = string.Join(", ", Luts.All.Select(l => l.Name));
                var custom = LutLibrary.UserLutNames;
                return custom.Count > 0
                    ? Strings.TF("con.luts.custom", builtIn, string.Join(", ", custom))
                    : Strings.TF("con.luts.none", builtIn);
            }

            case "lut":
            {
                if (args.Count < 2) return Strings.T("con.lut.usage");
                string query = string.Join(' ', args.Skip(1)).Trim();
                if (query.Equals("off", StringComparison.OrdinalIgnoreCase))
                {
                    SetSetting(group, s, nameof(LooksSettings.Lut), Looks.Off);
                    LookValues.OnChanged(group, s, nameof(LooksSettings.Lut));
                    SyncAll(s);
                    return Strings.T("con.lut.off");
                }
                var match = Luts.All.FirstOrDefault(l =>
                    string.Equals(l.Name, query, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(l.Name, "PZA LUT - " + query, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(l.LutId, query, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    PixelPass.Bypass = false;
                    SetSetting(group, s, nameof(LooksSettings.Lut), match.Name);
                    LookValues.OnChanged(group, s, nameof(LooksSettings.Lut));
                    SyncAll(s);
                    return Strings.TF("con.lut.set", match.Name);
                }
                if (LutLibrary.SelectUserLut(query))
                {
                    PixelPass.Bypass = false;
                    SetSetting(group, s, nameof(LooksSettings.Lut), Luts.CustomFilePreset);
                    LookValues.OnChanged(group, s, nameof(LooksSettings.Lut));
                    SyncAll(s);
                    return Strings.TF("con.lut.custom", query);
                }
                return Strings.TF("con.lut.missing", query);
            }

            case "set":
            {
                if (args.Count < 3) return Strings.T("con.set.usage");
                string key = args[1];
                string val = string.Join(' ', args.Skip(2)).Trim();
                var prop = typeof(LooksSettings).GetProperty(key);
                if (prop is null) return Strings.TF("con.set.unknown", key);
                object parsed;
                if (prop.PropertyType == typeof(string)) parsed = val;
                else if (prop.PropertyType == typeof(bool) && bool.TryParse(val, out bool b)) parsed = b;
                else if (prop.PropertyType == typeof(int) && int.TryParse(val, CultureInfo.InvariantCulture, out int iv)) parsed = iv;
                else if (prop.PropertyType == typeof(float) && float.TryParse(val, CultureInfo.InvariantCulture, out float fv) && float.IsFinite(fv)) parsed = fv;
                else return Strings.TF("con.set.badval", val, key, prop.PropertyType.Name);
                PixelPass.Bypass = false;
                SetSetting(group, s, key, parsed);
                LookValues.OnChanged(group, s, key);
                SyncAll(s);
                return Strings.TF("con.set.ok", key, Convert.ToString(parsed, CultureInfo.InvariantCulture) ?? "");
            }

            default:
                return Strings.TF("con.unknown", args[0], Usage);
        }
    }

    static string Status(LooksSettings s)
    {
        var active = new List<string>();
        if (s.ToonOn) active.Add($"Toon={s.Toon}{(s.ToonCharPop ? "+CharPop" : "")}");
        if (s.HalationOn) active.Add($"Halation={s.Halation}");
        if (s.N64On) active.Add($"N64={s.N64}");
        if (s.KuwaharaOn) active.Add($"Kuwahara={s.Kuwahara}");
        if (s.OutlineOn) active.Add($"Outline={s.Outline}");
        if (s.TiltOn) active.Add($"Tilt={s.TiltShift}");
        if (s.FisheyeOn) active.Add($"Fisheye={s.Fisheye}");
        if (s.LutOn) active.Add($"Lut={s.Lut}");
        if (s.NoirOn) active.Add($"Noir={s.Noir}");
        if (s.HalftoneOn) active.Add($"Halftone={s.Halftone}");
        if (s.PixelOn) active.Add($"Look={s.Look}");
        if (s.ScreenOn) active.Add($"Screen={s.Screen}");
        if (s.LetterboxOn) active.Add($"Letterbox={s.Letterbox}");
        if (s.MeitouLook != Looks.Off) active.Add($"MeitouLook={s.MeitouLook}");
        string list = active.Count > 0 ? string.Join(", ", active) : Strings.T("con.none");
        return Strings.TF("con.status",
            Version,
            Strings.T(PixelPass.Bypass ? "con.state.bypassed" : "con.state.on"),
            Strings.T(s.Split ? "con.state.on" : "con.state.off"),
            PixelPass.Passes.Count.ToString(CultureInfo.InvariantCulture),
            list);
    }

    static void SyncAll(LooksSettings s)
    {
        MeitouLetterbox.Sync(s);
        ToonLive.Sync(s);
        PixelPass.SyncEnabled();
    }

    static void SetSetting(ModSettingsGroup? group, LooksSettings s, string key, object value)
    {
        var setting = group?.Settings.FirstOrDefault(x => x.Key == key);
        if (setting is not null) setting.Set(value);
        else typeof(LooksSettings).GetProperty(key)?.SetValue(s, value);
    }
}
