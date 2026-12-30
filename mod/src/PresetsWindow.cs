// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// Named Preset Manager window registered natively via Meitou 0.25.0's ModContext.AddWindow + ModContext.Interface (no Harmony UI hooks).
// Saves, loads, overwrites, and deletes presets in <mod folder>\presets\, and generates/imports compact PZAFX1:... share codes for Discord.
using System.Globalization;
using System.Text;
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
    static string? s_status;

    public static string LayoutXml() => L.Doc(L.Window("Root", Strings.T("win.title"), 0.31, 0.14, 0.38, 0.68,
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

        b.Text["Root"] = Strings.T("win.title");
        b.Text["Tabs@tab0"] = Strings.T("win.tab.presets");
        b.Text["Tabs@tab1"] = Strings.T("win.tab.help");
        b.Text["lbName"] = Strings.T("win.lbl.name");
        b.Text["edName"] = s_name;
        b.Text["Save"] = Strings.T("win.btn.save");
        b.Text["lbList"] = Strings.TF("win.lbl.list", s_presets.Count.ToString(CultureInfo.InvariantCulture));
        b.Lists["lstPresets"] = s_presets.Select((p, i) => new UiListItem(i.ToString(), p.Name)).ToList();
        if (s_selected >= 0) b.SelectedItems["lstPresets"] = s_selected;
        b.Text["Load"] = Strings.T("win.btn.load");
        b.Text["Share"] = Strings.T("win.btn.share");
        b.Text["Delete"] = Strings.T("win.btn.delete");
        b.Text["lbShare"] = Strings.T("win.lbl.share");
        b.Text["edShare"] = s_share;
        b.Text["Import"] = Strings.T("win.btn.import");
        b.Text["lbStatus"] = s_status ?? Strings.T("win.status.init");
        b.Lists["lstHelp"] = WrapHelp(string.Join("\n\n",
            Strings.T("win.help.1.hdr") + "\n" + Strings.T("win.help.1.body"),
            Strings.T("win.help.2.hdr") + "\n" + Strings.T("win.help.2.body"),
            Strings.T("win.help.3.hdr") + "\n" + Strings.T("win.help.3.body"),
            Strings.T("win.help.4.hdr") + "\n" + Strings.T("win.help.4.body"),
            Strings.T("win.help.5.hdr") + "\n" + Strings.T("win.help.5.body"),
            Strings.T("win.help.6.hdr") + "\n" + Strings.T("win.help.6.body")));
    }

    static bool IsWide(char c) => (int)c is (>= 0x1100 and <= 0x115F) or (>= 0x2E80 and <= 0xA4CF)
        or (>= 0xAC00 and <= 0xD7A3) or (>= 0xF900 and <= 0xFAFF) or (>= 0xFE10 and <= 0xFE6F) or (>= 0xFF00 and <= 0xFF60);

    static int DisplayCols(string s) { int n = 0; foreach (char c in s) n += IsWide(c) ? 2 : 1; return n; }

    static List<UiListItem> WrapHelp(string text)
    {
        const int MaxCols = 64;
        var items = new List<UiListItem>();
        int idx = 0;
        foreach (string para in text.Split('\n'))
        {
            if (para.Length == 0) { items.Add(new UiListItem((idx++).ToString(), "")); continue; }
            var line = new StringBuilder();
            int cols = 0;
            int i = 0;
            while (i < para.Length)
            {
                if (para[i] == ' ')
                {
                    if (cols > 0 && cols + 1 <= MaxCols) { line.Append(' '); cols++; }
                    i++;
                    continue;
                }
                if (IsWide(para[i]))
                {
                    if (cols + 2 > MaxCols && cols > 0)
                    {
                        items.Add(new UiListItem((idx++).ToString(), line.ToString().TrimEnd()));
                        line.Clear(); cols = 0;
                    }
                    line.Append(para[i++]); cols += 2;
                    continue;
                }
                int start = i;
                while (i < para.Length && para[i] != ' ' && !IsWide(para[i])) i++;
                string word = para[start..i];
                int wCols = DisplayCols(word);
                if (cols > 0 && cols + wCols > MaxCols)
                {
                    items.Add(new UiListItem((idx++).ToString(), line.ToString().TrimEnd()));
                    line.Clear(); cols = 0;
                }
                line.Append(word); cols += wCols;
            }
            if (line.Length > 0) items.Add(new UiListItem((idx++).ToString(), line.ToString().TrimEnd()));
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
        if (string.IsNullOrEmpty(s_folder)) { s_status = Strings.T("err.nofolder"); return; }
        if (RecommendedPresets.IsRecommended(s_name)) { s_status = Strings.T("win.status.builtin"); return; }
        if (PresetStore.Save(s_folder, s_name, PixelPass.Settings, out string err) is { } saved)
        {
            Refresh();
            s_selected = s_presets.FindIndex(p => string.Equals(p.Name, saved, StringComparison.OrdinalIgnoreCase));
            s_name = saved;
            s_status = Strings.TF("win.status.saved", saved);
            Log.Line($"presets: saved '{saved}'");
        }
        else s_status = Strings.TF("err.save.failed", err);
    }

    static void LoadSelected()
    {
        if (s_selected < 0 || s_selected >= s_presets.Count) { s_status = Strings.T("win.status.pick"); return; }
        string name = s_presets[s_selected].Name;
        if (RecommendedPresets.Find(name) is { } rec)
        {
            PresetStore.Apply(rec, PixelPass.Settings, LooksApi.Group);
            MeitouLetterbox.Sync(PixelPass.Settings);
            ToonLive.Sync(PixelPass.Settings);
            PixelPass.SyncEnabled();
            s_status = Strings.TF("win.status.loaded.rec", name, RecommendedPresets.Blurb(name));
            Log.Line($"presets: loaded recommended '{name}'");
            return;
        }
        if (PresetStore.Load(s_folder, name, PixelPass.Settings, LooksApi.Group, out string err))
        {
            MeitouLetterbox.Sync(PixelPass.Settings);
            ToonLive.Sync(PixelPass.Settings);
            PixelPass.SyncEnabled();
            s_status = Strings.TF("win.status.loaded", name);
            Log.Line($"presets: loaded '{name}'");
        }
        else s_status = Strings.TF("err.load.failed", err);
    }

    static void DeleteSelected()
    {
        if (s_selected < 0 || s_selected >= s_presets.Count) { s_status = Strings.T("win.status.pick"); return; }
        string name = s_presets[s_selected].Name;
        if (PresetStore.Delete(s_folder, name, out string err))
        {
            s_selected = -1;
            Refresh();
            s_status = Strings.TF("win.status.deleted", name);
            Log.Line($"presets: deleted '{name}'");
        }
        else s_status = Strings.TF("err.delete.failed", err);
    }

    static void ExportShareCode()
    {
        string name = PresetStore.SafeFileName(s_name) ?? (s_selected >= 0 && s_selected < s_presets.Count ? s_presets[s_selected].Name : "Custom");
        var data = PresetStore.Capture(name, PixelPass.Settings, nonDefaultOnly: true);
        s_share = PresetStore.EncodeShareCode(data);
        s_status = Strings.TF("win.status.exported", data.Name, s_share.Length.ToString(CultureInfo.InvariantCulture));
        Log.Line($"presets: exported share code for '{data.Name}' ({s_share.Length} chars)");
    }

    static void ImportShareCode()
    {
        if (PresetStore.DecodeShareCode(s_share) is not { } data)
        {
            s_status = Strings.T("win.status.badshare");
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
        s_status = saved is not null ? Strings.TF("win.status.imported.saved", saved) : Strings.TF("win.status.imported", data.Name);
        Log.Line($"presets: imported '{data.Name}' ({data.Values.Count} values)");
    }
}
