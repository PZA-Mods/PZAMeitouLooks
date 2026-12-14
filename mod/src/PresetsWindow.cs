// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// Named Preset Manager window registered natively via Meitou 0.25.0's ModContext.AddWindow + ModContext.Interface (no Harmony UI hooks).
// Saves, loads, overwrites, and deletes presets in <mod folder>\presets\, and generates/imports compact PZAFX1:... share codes for Discord.
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using Meitou.Modding;
using L = PZA.MeitouUi.PzaLayout;

namespace PZA.Looks.Meitou;

public static class PresetsWindow
{
    public const string Id = "presets";

    static ModInterface? s_ui;
    static string s_folder = "";
    static List<PresetData> s_presets = [];
    static int s_selected = -1;
    static string s_name = "";
    static string s_share = "";
    static string s_status = "Type a name and click Save, or pick a saved preset to Load.";

    public static string LayoutXml() => L.Doc(L.Window("Root", "PZA'S POST-FX PRESETS", 0.31, 0.14, 0.38, 0.68,
        L.Tabs("Tabs", 0.03, 0.02, 0.94, 0.96,
            ("TabPresets", [
                L.Text("lbName", 0.03, 0.01, 0.94, 0.05),
                L.Edit("edName", 0.03, 0.065, 0.68, 0.065, maxLength: PresetStore.MaxNameLength),
                L.Button("Save", 0.73, 0.065, 0.24, 0.065, isDefault: true),
                L.Text("lbList", 0.03, 0.145, 0.94, 0.05),
                L.List("lstPresets", 0.03, 0.20, 0.94, 0.35),
                L.Button("Load", 0.03, 0.565, 0.29, 0.065),
                L.Button("Share", 0.355, 0.565, 0.29, 0.065),
                L.Button("Delete", 0.68, 0.565, 0.29, 0.065),
                L.Text("lbShare", 0.03, 0.65, 0.94, 0.05),
                L.Edit("edShare", 0.03, 0.705, 0.68, 0.065, maxLength: 4096),
                L.Button("Import", 0.73, 0.705, 0.24, 0.065),
                L.Text("lbStatus", 0.03, 0.79, 0.94, 0.19, wrap: true),
            ]),
            L.HelpList("TabHelp", "lstHelp"))));

    public static void Setup(ModContext context)
    {
        s_folder = context.Folder;
        s_ui = context.Interface;
        Refresh();
        context.AddWindow(Id, MyGuiReader.ParseLayout(LayoutXml()), Bind, OnEvent);
    }

    public static void Setup(string modFolder)
    {
        s_folder = modFolder;
        Refresh();
    }

    public static bool IsOpen => s_ui is not null && s_ui.IsWindowOpen(Id);

    public static void Open()
    {
        Refresh();
        if (s_ui is null) { Log.Line("presets: asked to open, but ModInterface is not bound"); return; }
        Log.Line("presets: opening the Presets manager");
        s_ui.OpenWindow(Id);
    }

    public static void Close() => s_ui?.CloseWindow(Id);

    public static void Refresh()
    {
        if (string.IsNullOrEmpty(s_folder)) return;
        string? keep = s_selected >= 0 && s_selected < s_presets.Count ? s_presets[s_selected].Name : null;
        s_presets = [.. RecommendedPresets.All, .. PresetStore.List(s_folder).Where(p => !RecommendedPresets.IsRecommended(p.Name))];
        s_selected = keep is not null ? s_presets.FindIndex(p => string.Equals(p.Name, keep, StringComparison.OrdinalIgnoreCase)) : -1;
    }

    static void Enable(UiBindings b, params string[] names)
    {
        foreach (string n in names) { b.Disabled.Remove(n); b.Actions[n] = n; }
    }

    static void Bind(UiWindowBind w)
    {
        var b = w.Bindings;
        bool hasSel = s_selected >= 0 && s_selected < s_presets.Count;
        Enable(b, "Save", "Share", "Import");
        bool builtIn = hasSel && RecommendedPresets.IsRecommended(s_presets[s_selected].Name);
        if (hasSel) Enable(b, "Load");
        else b.Disabled.Add("Load");
        if (hasSel && !builtIn) Enable(b, "Delete");
        else b.Disabled.Add("Delete");

        b.Text["Root"] = "PZA'S POST-FX PRESETS";
        b.Text["Tabs@tab0"] = "PRESETS";
        b.Text["Tabs@tab1"] = "HELP";
        b.Text["lbName"] = "Preset name (saves all active Post-FX settings & sliders):";
        b.Text["edName"] = s_name;
        b.Text["Save"] = "Save";
        b.Text["lbList"] = $"Presets ({s_presets.Count}; [PZA] = recommended, built in) — double-click to load:";
        b.Lists["lstPresets"] = s_presets.Select((p, i) => new UiListItem(i.ToString(), p.Name)).ToList();
        if (s_selected >= 0) b.SelectedItems["lstPresets"] = s_selected;
        b.Text["Load"] = "Load";
        b.Text["Share"] = "Share code";
        b.Text["Delete"] = "Delete";
        b.Text["lbShare"] = "Share code (PZAFX1:...) — click Share code to export, or paste & Import:";
        b.Text["edShare"] = s_share;
        b.Text["Import"] = "Import";
        b.Text["lbStatus"] = s_status;
        b.Lists["lstHelp"] = WrapHelp(
            "SAVING PRESETS\nType a name in the top box and click Save. Every Post-FX effect and slider (Outline, Pixel Art, Tilt-Shift, Kuwahara, N64, Toon, Noir, Halftone, Screen, Meitou Look) is saved to mods\\PZAPostFX\\presets\\<name>.json. Saving with an existing name overwrites it.\n\n"
            + "LOADING & DELETING\nClick a preset in the list and press Load (or double-click it). All sliders in Settings > Graphics > Post-FX update immediately, including live Toon and Character cel pop.\n\n"
            + "SHARING ON DISCORD & MEITOU LOOK PRESETS\nPost-FX settings participate directly in Meitou's native Look Presets and LookBar share codes! You can also click 'Share code' here to copy a compact PZAFX1:... code for Post-FX alone, or paste & Import someone else's code.\n\n"
            + "RECOMMENDED PRESETS\nThe [PZA] presets at the top ship with the mod: Anime, Hyper Realistic, Cinematic, Painted Miniature, Comic Book, Film Noir, Retro PS1 and 16-Bit Miniature. Load one to try it; save under your own name to keep changes.\n\n"
            + "CONSOLE COMMANDS\nOpen the dev console and run 'postfx' (status), 'postfx preset <name>', 'postfx off', 'postfx on', 'postfx split', or 'postfx share'.\n\n"
            + "OPENING THIS WINDOW\nClick 'Open' next to 'Presets manager' in Settings > Graphics > Post-FX, or open it from F10 > Mods. Esc closes it; F7 hides it with the HUD.");
    }

    static List<UiListItem> WrapHelp(string text)
    {
        var items = new List<UiListItem>();
        int idx = 0;
        foreach (string para in text.Split('\n'))
        {
            if (para.Length == 0) { items.Add(new UiListItem((idx++).ToString(), "")); continue; }
            string line = "";
            foreach (string word in para.Split(' '))
            {
                if (line.Length + word.Length + 1 > 64 && line.Length > 0)
                {
                    items.Add(new UiListItem((idx++).ToString(), line));
                    line = word;
                }
                else line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) items.Add(new UiListItem((idx++).ToString(), line));
        }
        return items;
    }

    static void OnEvent(MyGuiEvent e)
    {
        switch (e.Action)
        {
            case "text" when e.Widget == "edName":
                s_name = e.Text ?? "";
                break;
            case "text" when e.Widget == "edShare":
                s_share = e.Text ?? "";
                break;
            case "select" when e.Widget == "lstPresets":
                s_selected = (int)Math.Round(e.Value);
                if (s_selected >= 0 && s_selected < s_presets.Count) s_name = s_presets[s_selected].Name;
                break;
            case "accept" when e.Widget == "lstPresets":
                s_selected = (int)Math.Round(e.Value);
                LoadSelected();
                break;
            case "Save":
                SaveCurrent();
                break;
            case "Load":
                LoadSelected();
                break;
            case "Delete":
                DeleteSelected();
                break;
            case "Share":
                ExportShareCode();
                break;
            case "Import":
                ImportShareCode();
                break;
        }
    }

    static void SaveCurrent()
    {
        if (string.IsNullOrEmpty(s_folder)) { s_status = "Mod folder not set."; return; }
        if (RecommendedPresets.IsRecommended(s_name)) { s_status = "[PZA] names are the built-in presets: save under your own name."; return; }
        if (PresetStore.Save(s_folder, s_name, PixelPass.Settings, out string err) is { } saved)
        {
            Refresh();
            s_selected = s_presets.FindIndex(p => string.Equals(p.Name, saved, StringComparison.OrdinalIgnoreCase));
            s_name = saved;
            s_status = $"Saved preset '{saved}'.";
            Log.Line($"presets: saved '{saved}'");
        }
        else s_status = "Save failed: " + err;
    }

    static void LoadSelected()
    {
        if (s_selected < 0 || s_selected >= s_presets.Count) { s_status = "Select a preset first."; return; }
        string name = s_presets[s_selected].Name;
        if (RecommendedPresets.Find(name) is { } rec)
        {
            PresetStore.Apply(rec, PixelPass.Settings, LooksApi.Group);
            MeitouLetterbox.Sync(PixelPass.Settings);
            ToonLive.Sync(PixelPass.Settings);
            PixelPass.SyncEnabled();
            s_status = $"Loaded '{name}': {RecommendedPresets.Blurb(name)}.";
            Log.Line($"presets: loaded recommended '{name}'");
            return;
        }
        if (PresetStore.Load(s_folder, name, PixelPass.Settings, LooksApi.Group, out string err))
        {
            MeitouLetterbox.Sync(PixelPass.Settings);
            ToonLive.Sync(PixelPass.Settings);
            PixelPass.SyncEnabled();
            s_status = $"Loaded preset '{name}'.";
            Log.Line($"presets: loaded '{name}'");
        }
        else s_status = "Load failed: " + err;
    }

    static void DeleteSelected()
    {
        if (s_selected < 0 || s_selected >= s_presets.Count) { s_status = "Select a preset first."; return; }
        string name = s_presets[s_selected].Name;
        if (PresetStore.Delete(s_folder, name, out string err))
        {
            s_selected = -1;
            Refresh();
            s_status = $"Deleted preset '{name}'.";
            Log.Line($"presets: deleted '{name}'");
        }
        else s_status = "Delete failed: " + err;
    }

    static void ExportShareCode()
    {
        string name = PresetStore.SafeFileName(s_name) ?? (s_selected >= 0 && s_selected < s_presets.Count ? s_presets[s_selected].Name : "Custom");
        var data = PresetStore.Capture(name, PixelPass.Settings, nonDefaultOnly: true);
        s_share = PresetStore.EncodeShareCode(data);
        s_status = $"Share code generated for '{data.Name}' ({s_share.Length} chars) — click the Share box and press Ctrl+C.";
        Log.Line($"presets: exported share code for '{data.Name}' ({s_share.Length} chars)");
    }

    static void ImportShareCode()
    {
        if (PresetStore.DecodeShareCode(s_share) is not { } data)
        {
            s_status = "Invalid share code (expected PZAFX1:...).";
            return;
        }
        PresetStore.Apply(data, PixelPass.Settings, LooksApi.Group);
        MeitouLetterbox.Sync(PixelPass.Settings);
        ToonLive.Sync(PixelPass.Settings);
        PixelPass.SyncEnabled();
        if (RecommendedPresets.IsRecommended(data.Name)) data = data with { Name = data.Name[RecommendedPresets.Prefix.Length..].Trim() + " (shared)" };
        string? saved = string.IsNullOrEmpty(s_folder) ? null : PresetStore.Save(s_folder, data.Name, PixelPass.Settings, out _);
        Refresh();
        if (saved is not null)
        {
            s_selected = s_presets.FindIndex(p => string.Equals(p.Name, saved, StringComparison.OrdinalIgnoreCase));
            s_name = saved;
        }
        s_status = saved is not null ? $"Imported and saved preset '{saved}'." : $"Imported preset '{data.Name}'.";
        Log.Line($"presets: imported '{data.Name}' ({data.Values.Count} values)");
    }
}
