// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// Official dev-console commands registered via Meitou 0.25.0's ModContext.AddConsoleCommand("postfx", ...).
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public static class ConsoleCommands
{
    public const string Name = "postfx";
    public const string Usage = "postfx [status | on | off | split [on|off] | preset <name> | share [name] | presets]";
    public const string Help = "Control PZA's Post-FX live: status, master bypass (on/off), compare split, load preset, export share code, or open Presets window.";

    public static void Register(ModContext context)
    {
        string folder = context.Folder;
        context.AddConsoleCommand(Name, Usage, Help, ctx => Run(ctx.Arguments, PixelPass.Settings, LooksApi.Group, folder));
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
                return "PZA Post-FX bypassed (OFF). Run 'postfx on' to restore.";

            case "on":
                PixelPass.Bypass = false;
                SyncAll(s);
                return "PZA Post-FX active (ON).";

            case "split":
                bool next = args.Count > 1
                    ? args[1].Equals("on", StringComparison.OrdinalIgnoreCase) || args[1] == "1" || args[1].Equals("true", StringComparison.OrdinalIgnoreCase)
                    : !s.Split;
                SetSetting(group, s, nameof(LooksSettings.Split), next);
                return $"Compare split {(s.Split ? "ON" : "OFF")}.";

            case "presets":
                PresetsWindow.Open();
                return "Opened PZA's Post-FX Presets window.";

            case "share":
            {
                string name = args.Count > 1 ? string.Join(' ', args.Skip(1)) : "Console";
                var data = PresetStore.Capture(name, s, nonDefaultOnly: true);
                return PresetStore.EncodeShareCode(data);
            }

            case "preset":
            {
                if (args.Count < 2) return "Usage: postfx preset <name>  (e.g. 'postfx preset Anime' or a saved preset name)";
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
                    return $"Loaded recommended preset '{rec.Name}'.";
                }
                if (!string.IsNullOrEmpty(modFolder) && PresetStore.Load(modFolder, query, s, group, out string err))
                {
                    PixelPass.Bypass = false;
                    SyncAll(s);
                    return $"Loaded preset '{query}'.";
                }
                string avail = string.Join(", ", RecommendedPresets.All.Select(p => p.Name[RecommendedPresets.Prefix.Length..]));
                return $"Preset '{query}' not found. Built-in presets: {avail}";
            }

            default:
                return $"Unknown subcommand '{args[0]}'. {Usage}";
        }
    }

    static string Status(LooksSettings s)
    {
        var active = new List<string>();
        if (s.ToonOn) active.Add($"Toon={s.Toon}{(s.ToonCharPop ? "+CharPop" : "")}");
        if (s.N64On) active.Add($"N64={s.N64}");
        if (s.KuwaharaOn) active.Add($"Kuwahara={s.Kuwahara}");
        if (s.OutlineOn) active.Add($"Outline={s.Outline}");
        if (s.TiltOn) active.Add($"Tilt={s.TiltShift}");
        if (s.FisheyeOn) active.Add($"Fisheye={s.Fisheye}");
        if (s.NoirOn) active.Add($"Noir={s.Noir}");
        if (s.HalftoneOn) active.Add($"Halftone={s.Halftone}");
        if (s.PixelOn) active.Add($"Look={s.Look}");
        if (s.ScreenOn) active.Add($"Screen={s.Screen}");
        if (s.LetterboxOn) active.Add($"Letterbox={s.Letterbox}");
        if (s.MeitouLook != Looks.Off) active.Add($"MeitouLook={s.MeitouLook}");
        string list = active.Count > 0 ? string.Join(", ", active) : "none";
        return $"PZA Post-FX 0.8.1 [{(PixelPass.Bypass ? "BYPASSED" : "ON")}] Split={(s.Split ? "ON" : "OFF")} Passes={PixelPass.Passes.Count}: {list}";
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
