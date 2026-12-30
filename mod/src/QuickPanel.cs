// PZA's Post-FX for Meitou (0.9.0). Author: PZA. Licence: GPLv3 or later.
// Native GPU-rendered Meitou UI Quick-Panel (ModContext.MeitouUi: AddUtilityPill + AddPanel).
// Gives 1-click access to Post-FX live over the world (no Settings menu, no Esc):
//   - Compact "FX" pill in the HUD utility strip
//   - 1-click ON/OFF bypass, Split Compare, + Quick Save (auto-named Custom 1, Custom 2, ...), and Manage/Share
//   - Live Outline chips (Off / Fine / Crisp / Ink / Custom) + live Thickness & Strength sliders
//   - Quick LUT & 35mm Halation cycle buttons
//   - Scrollable 1-click Preset list: Saved User Presets (with inline Update & Delete) + [PZA] Recommended Presets
using System.Globalization;
using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public static class QuickPanel
{
    public const string Id = "quick";
    const string PillId = "fx";

    static ModInterface? s_ui;
    static string s_folder = "";
    static List<PresetData> s_userPresets = [];
    static string s_toast = "";

    public static void Setup(ModContext context)
    {
        s_folder = context.Folder;
        s_ui = context.Interface;
        RefreshUserPresets();

        context.MeitouUi.AddUtilityPill(PillId, 50, DrawPill);
        context.MeitouUi.AddPanel(Id, new MeitouPanelOptions(
            Title: Strings.T("qp.title"),
            Width: 440f,
            Height: 520f,
            Draggable: true,
            Closable: true,
            HoldPause: false), DrawPanel);
    }

    public static bool IsOpen => s_ui is not null && s_ui.IsWindowOpen(Id);

    /// <summary>Opens the native Meitou UI Quick-Panel when Meitou UI is active; falls back to the classic PresetsWindow in Faithful UI.</summary>
    public static void OpenSmart()
    {
        RefreshUserPresets();
        if (s_ui is not null && s_ui.OpenWindow(Id))
            return;
        PresetsWindow.Open();
    }

    public static void Toggle()
    {
        if (s_ui is null) return;
        if (s_ui.IsWindowOpen(Id)) s_ui.CloseWindow(Id);
        else { RefreshUserPresets(); s_ui.OpenWindow(Id); }
    }

    public static void RefreshUserPresets()
    {
        if (string.IsNullOrEmpty(s_folder)) { s_userPresets = []; return; }
        s_userPresets = PresetStore.List(s_folder)
            .Where(p => !RecommendedPresets.IsRecommended(p.Name))
            .ToList();
    }

    static bool AnyEffectActive(LooksSettings s) => !PixelPass.Bypass && (
        s.OutlineOn || s.LutOn || s.HalationOn || s.KuwaharaOn || s.ToonOn || s.PixelOn
        || s.TiltOn || s.FisheyeOn || s.N64On || s.NoirOn || s.HalftoneOn || s.ScreenOn
        || s.LetterboxOn || s.MeitouLook != Looks.Off);

    static void DrawPill(MeitouHudContext ctx, IMeitouCanvas c, UiRect r)
    {
        bool active = AnyEffectActive(PixelPass.Settings);
        bool open = IsOpen;
        string tip = open ? Strings.T("qp.pill.close") : Strings.T("qp.pill.open");
        if (c.Button("pill_fx", r, "FX", selected: open || active, tooltip: tip))
            Toggle();
    }

    static void DrawPanel(MeitouHudContext ctx, IMeitouCanvas c, UiRect r)
    {
        var s = PixelPass.Settings;
        var g = LooksApi.Group;
        float pad = 10f;
        float x = r.X + pad;
        float w = r.Width - pad * 2f;
        float y = r.Y + pad;

        // ---- Row 1: Master controls (ON/OFF | Compare | + Quick Save | Rename/Share) ----
        float btnH = 26f;
        float gap = 6f;
        float w1 = (w - gap * 3f) * 0.22f;
        float w2 = (w - gap * 3f) * 0.24f;
        float w3 = (w - gap * 3f) * 0.28f;
        float w4 = w - w1 - w2 - w3 - gap * 3f;

        if (c.Button("bypass", new UiRect(x, y, w1, btnH), PixelPass.Bypass ? Strings.T("qp.fx.off") : Strings.T("qp.fx.on"), selected: !PixelPass.Bypass,
            tooltip: Strings.T("qp.fx.tip")))
        {
            PixelPass.Bypass = !PixelPass.Bypass;
            SyncAll(s);
            s_toast = PixelPass.Bypass ? Strings.T("qp.toast.bypass.off") : Strings.T("qp.toast.bypass.on");
        }
        if (c.Button("split", new UiRect(x + w1 + gap, y, w2, btnH), s.Split ? Strings.T("qp.split.on") : Strings.T("qp.split.off"), selected: s.Split,
            tooltip: Strings.T("qp.split.tip")))
        {
            Set(g, s, nameof(LooksSettings.Split), !s.Split);
            s_toast = s.Split ? Strings.T("qp.toast.split.on") : Strings.T("qp.toast.split.off");
        }
        if (c.PaperButton("qsave", new UiRect(x + w1 + w2 + gap * 2f, y, w3, btnH), Strings.T("qp.qsave"),
            tooltip: Strings.T("qp.qsave.tip")))
        {
            QuickSave(s);
        }
        if (c.Button("manage", new UiRect(x + w1 + w2 + w3 + gap * 3f, y, w4, btnH), Strings.T("qp.share"),
            tooltip: Strings.T("qp.share.tip")))
        {
            PresetsWindow.Open();
        }
        y += btnH + 8f;
        c.Rule(x, y, w, soft: true);
        y += 8f;

        // ---- Row 2: Live Outline Quick Strip ----
        c.Text(Strings.T("qp.outline.hdr"), x, y, 11f, uppercase: true);
        y += 16f;
        string[] olKeys = ["qp.ol.off", "qp.ol.fine", "qp.ol.crisp", "qp.ol.ink", "qp.ol.custom"];
        string[] olValues = [Looks.Off, "PZA Outline - Fine", "PZA Outline", "PZA Outline - Ink", Looks.Custom];
        float chipW = (w - gap * (olKeys.Length - 1)) / olKeys.Length;
        for (int i = 0; i < olKeys.Length; i++)
        {
            string label = Strings.T(olKeys[i]);
            bool sel = string.Equals(s.Outline, olValues[i], StringComparison.Ordinal);
            if (c.Button("ol_" + i, new UiRect(x + i * (chipW + gap), y, chipW, 24f), label, selected: sel))
            {
                PixelPass.Bypass = false;
                Set(g, s, nameof(LooksSettings.Outline), olValues[i]);
                LookValues.OnChanged(g, s, nameof(LooksSettings.Outline));
                SyncAll(s);
                s_toast = Strings.TF("qp.toast.outline", label);
            }
        }
        y += 28f;

        if (s.OutlineOn)
        {
            float halfW = (w - gap) * 0.5f;
            c.Text(Strings.TF("qp.ol.thick", s.OlThickness.ToString("0.00", CultureInfo.InvariantCulture)), x, y, 11f);
            c.Text(Strings.TF("qp.ol.str", s.OlStrength.ToString("0.00", CultureInfo.InvariantCulture)), x + halfW + gap, y, 11f);
            y += 15f;
            float newThick = MathF.Round(c.Slider("ol_thick", new UiRect(x, y, halfW, 18f), s.OlThickness, 0.5f, 4f, Strings.T("qp.ol.thick.tip")) * 4f) / 4f;
            float newStr = MathF.Round(c.Slider("ol_str", new UiRect(x + halfW + gap, y, halfW, 18f), s.OlStrength, 0f, 1f, Strings.T("qp.ol.str.tip")) * 100f) / 100f;
            if (MathF.Abs(newThick - s.OlThickness) > 0.001f)
            {
                Set(g, s, nameof(LooksSettings.OlThickness), newThick);
                LookValues.OnChanged(g, s, nameof(LooksSettings.OlThickness));
                SyncAll(s);
            }
            if (MathF.Abs(newStr - s.OlStrength) > 0.001f)
            {
                Set(g, s, nameof(LooksSettings.OlStrength), newStr);
                LookValues.OnChanged(g, s, nameof(LooksSettings.OlStrength));
                SyncAll(s);
            }
            y += 24f;
        }

        // ---- Row 3: Quick LUT & 35mm Halation cycle buttons ----
        float half = (w - gap) * 0.5f;
        string lutShort = s.Lut == Looks.Off ? Strings.T("qp.lut.off") : Strings.TF("qp.lut.on", s.Lut.Replace("PZA LUT - ", ""));
        if (c.Button("cyc_lut", new UiRect(x, y, half, 24f), Fit(lutShort, 24), selected: s.LutOn,
            tooltip: Strings.T("qp.lut.tip")))
        {
            CycleList(g, s, nameof(LooksSettings.Lut), Luts.Names);
            s_toast = Strings.TF("qp.toast.lut", s.Lut);
        }
        string halShort = s.Halation == Looks.Off ? Strings.T("qp.hal.off") : Strings.TF("qp.hal.on", s.Halation.Replace("PZA Halation - ", ""));
        if (c.Button("cyc_hal", new UiRect(x + half + gap, y, half, 24f), Fit(halShort, 24), selected: s.HalationOn,
            tooltip: Strings.T("qp.hal.tip")))
        {
            CycleList(g, s, nameof(LooksSettings.Halation), Halations.Names);
            s_toast = Strings.TF("qp.toast.hal", s.Halation);
        }
        y += 30f;
        c.Rule(x, y, w, soft: true);
        y += 8f;

        // ---- Row 4: Scrollable 1-Click Presets (Saved User Presets + [PZA] Recommended) ----
        float footerH = string.IsNullOrEmpty(s_toast) ? 0f : 22f;
        float listH = MathF.Max(80f, (r.Y + r.Height - pad - footerH) - y);
        var listRect = new UiRect(x, y, w, listH);

        float rowH = 26f;
        float rowGap = 4f;
        int recCount = RecommendedPresets.All.Count;
        float contentH = 18f + (s_userPresets.Count == 0 ? 22f : s_userPresets.Count * (rowH + rowGap))
            + 24f + ((recCount + 1) / 2) * (rowH + rowGap) + 8f;

        float scroll = c.BeginScrollWell("preset_scroll", listRect, contentH);
        float sy = listRect.Y + 4f - scroll;
        float sw = listRect.Width - 10f;
        float sx = listRect.X + 4f;

        // Saved user presets
        c.Text(Strings.TF("qp.saved.hdr", s_userPresets.Count.ToString(CultureInfo.InvariantCulture)), sx, sy, 11f, uppercase: true);
        sy += 16f;
        if (s_userPresets.Count == 0)
        {
            c.Text(Strings.T("qp.saved.empty"), sx, sy, 11f);
            sy += 22f;
        }
        else
        {
            float delW = 28f, updW = 54f;
            float nameW = sw - delW - updW - gap * 2f;
            for (int i = 0; i < s_userPresets.Count; i++)
            {
                var p = s_userPresets[i];
                if (c.Button("up_load_" + i, new UiRect(sx, sy, nameW, rowH), Fit(p.Name, 34),
                    tooltip: Strings.TF("qp.load.tip", p.Name)))
                {
                    PixelPass.Bypass = false;
                    PresetStore.Apply(p, s, g);
                    SyncAll(s);
                    s_toast = Strings.TF("qp.toast.loaded", p.Name);
                }
                if (c.Button("up_upd_" + i, new UiRect(sx + nameW + gap, sy, updW, rowH), Strings.T("qp.btn.save"),
                    tooltip: Strings.TF("qp.upd.tip", p.Name)))
                {
                    if (PresetStore.Save(s_folder, p.Name, s, out _) is not null)
                    {
                        RefreshUserPresets();
                        s_toast = Strings.TF("qp.toast.updated", p.Name);
                    }
                }
                if (c.Button("up_del_" + i, new UiRect(sx + nameW + updW + gap * 2f, sy, delW, rowH), "X", danger: true,
                    tooltip: Strings.TF("qp.del.tip", p.Name)))
                {
                    if (PresetStore.Delete(s_folder, p.Name, out _))
                    {
                        RefreshUserPresets();
                        s_toast = Strings.TF("qp.toast.deleted", p.Name);
                        break;
                    }
                }
                sy += rowH + rowGap;
            }
        }

        sy += 6f;
        c.Text(Strings.T("qp.rec.hdr"), sx, sy, 11f, uppercase: true);
        sy += 16f;
        float colW = (sw - gap) * 0.5f;
        for (int i = 0; i < recCount; i++)
        {
            var rec = RecommendedPresets.All[i];
            int col = i & 1;
            float bx = sx + col * (colW + gap);
            string label = rec.Name.StartsWith(RecommendedPresets.Prefix, StringComparison.Ordinal)
                ? rec.Name[RecommendedPresets.Prefix.Length..]
                : rec.Name;
            if (c.Button("rec_" + i, new UiRect(bx, sy, colW, rowH), Fit(label, 22),
                tooltip: RecommendedPresets.Blurb(rec.Name)))
            {
                PixelPass.Bypass = false;
                PresetStore.Apply(rec, s, g);
                SyncAll(s);
                s_toast = Strings.TF("qp.toast.loaded.rec", rec.Name);
            }
            if (col == 1 || i == recCount - 1) sy += rowH + rowGap;
        }

        c.EndScrollWell();

        if (!string.IsNullOrEmpty(s_toast))
            c.Text(Fit(s_toast, 56), x, r.Y + r.Height - pad - 16f, 11f);
    }

    static string Fit(string text, int maxChars) => text.Length <= maxChars ? text : text[..(maxChars - 1)] + ".";

    /// <summary>1-click auto-named save ("Custom 1", "Custom 2", ...) — zero typing required.</summary>
    public static string? QuickSave(LooksSettings s)
    {
        if (string.IsNullOrEmpty(s_folder)) { s_toast = Strings.T("err.nofolder"); return null; }
        RefreshUserPresets();
        string name = NextQuickName(s_userPresets.Select(p => p.Name));
        if (PresetStore.Save(s_folder, name, s, out string err) is { } saved)
        {
            RefreshUserPresets();
            PresetsWindow.Refresh();
            s_toast = Strings.TF("qp.toast.qsaved", saved);
            Log.Line($"quickpanel: saved '{saved}'");
            return saved;
        }
        s_toast = Strings.TF("err.save.failed", err);
        return null;
    }

    public static string NextQuickName(IEnumerable<string> existing)
    {
        var taken = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
        for (int i = 1; i < 1000; i++)
        {
            string candidate = $"Custom {i}";
            if (!taken.Contains(candidate)) return candidate;
        }
        return "Custom";
    }

    static void CycleList(ModSettingsGroup? g, LooksSettings s, string key, string[] names)
    {
        var prop = typeof(LooksSettings).GetProperty(key)!;
        string cur = (string)(prop.GetValue(s) ?? Looks.Off);
        // Skip "Custom" when cycling named presets
        var cycle = names.Where(n => n != Looks.Custom).ToArray();
        int idx = Array.IndexOf(cycle, cur);
        string next = cycle[(idx + 1) % cycle.Length];
        PixelPass.Bypass = false;
        Set(g, s, key, next);
        LookValues.OnChanged(g, s, key);
        SyncAll(s);
    }

    static void SyncAll(LooksSettings s)
    {
        MeitouLetterbox.Sync(s);
        ToonLive.Sync(s);
        PixelPass.SyncEnabled();
    }

    static void Set(ModSettingsGroup? group, LooksSettings s, string key, object value)
    {
        var setting = group?.Settings.FirstOrDefault(x => x.Key == key);
        if (setting is not null) setting.Set(value);
        else typeof(LooksSettings).GetProperty(key)?.SetValue(s, value);
    }
}
