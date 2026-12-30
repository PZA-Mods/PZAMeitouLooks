// PZA's Post-FX for Meitou. Author: PZA. Licence: GPLv3 or later.
// The Settings > Mods group (MeitouClient docs/modding.md "Settings"). Read by the passes every frame.
// 0.4.0 (user 2026-11-19: "much more customizability in the mod menu's settings, sliders"): every effect is a preset list (Off, the named
// presets, Custom) plus its own sub-group of sliders, shown while the effect is on. Picking a preset fills its sliders (LookValues); moving a
// slider turns that effect's list to Custom. The passes draw the SLIDERS' values, so a preset and its sliders are always the same picture.
// Every step below lands on each preset's values exactly (the offline check proves it), so picking a preset changes nothing by rounding.
// UI strings live in Strings (translatable; en now, ru / zh / ja before a 1.0).
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public sealed class LooksSettings
{
    // ---- Quick Panel, Presets & Compare (0.9.0: right at the top of Settings > Graphics > Post-FX, zero scrolling) -------------------------
    /// <summary>0.8.0 / 0.9.0: real Action button that opens the native Meitou UI Quick-Panel (or classic Presets Manager in Faithful UI).</summary>
    [Setting(Strings.En.PresetsLabel, Hint = Strings.En.PresetsHint, Tab = GraphicsTab.PostFx, Button = "Open")]
    public Action OpenPresets => QuickPanel.OpenSmart;

    /// <summary>Compare: the left half of the screen as Meitou draws it, the right half with the look.</summary>
    [Setting(Strings.En.SplitLabel, Hint = Strings.En.SplitHint, Tab = GraphicsTab.PostFx)]
    public bool Split { get; set; }

    // ---- Outline (0.4.0 / 0.7.0 / 0.9.0: right at the top of Post-FX, zero scrolling) ------------------------------------------------------
    /// <summary>0.4.0 / 0.7.0: PZA Outline, first in the chain (on the scene as Meitou draws it, before Tilt-Shift, Fisheye and the look). Off = none.</summary>
    [Setting(Strings.En.OutlineLabel, Hint = Strings.En.OutlineHint, Options = ["Off", "PZA Outline", "PZA Outline - Ink", "PZA Outline - Soft",
        "PZA Outline - Tilt-Shift", "PZA Outline - Stylized", "PZA Outline - Fine", "PZA Outline - Bold", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Outline { get; set; } = "Off";

    public bool OutlineOn => Outline != Looks.Off;

    [Setting(Strings.En.OlDepth, Hint = Strings.En.OlDepthHint, Min = 0.0005, Max = 0.05, Step = 0.0005, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float OlDepth { get; set; } = 0.003f;

    [Setting(Strings.En.OlNormal, Hint = Strings.En.OlNormalHint, Min = 0, Max = 2, Step = 0.01, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float OlNormal { get; set; } = 0.8f;

    [Setting(Strings.En.OlThickness, Hint = Strings.En.OlThicknessHint, Min = 0.5, Max = 4, Step = 0.25, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float OlThickness { get; set; } = 1f;

    /// <summary>0.7.6: the line width counts 1080p pixels and grows with the screen (2 pixels at 4K for 1). Not an Ol* key: turning it does
    /// not make the Outline list Custom (it is the player's screen, not the look).</summary>
    [Setting(Strings.En.OutlineScale, Hint = Strings.En.OutlineScaleHint, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx)]
    public bool OutlineScale { get; set; } = true;

    [Setting(Strings.En.Strength, Hint = Strings.En.OlStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float OlStrength { get; set; } = 0.8f;

    [Setting(Strings.En.OlRed, Hint = Strings.En.OlColourHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float OlRed { get; set; }

    [Setting(Strings.En.OlGreen, Hint = Strings.En.OlColourHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float OlGreen { get; set; }

    [Setting(Strings.En.OlBlue, Hint = Strings.En.OlColourHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float OlBlue { get; set; }

    [Setting(Strings.En.OlMaxDepth, Hint = Strings.En.OlMaxDepthHint, Min = 0.01, Max = 1, Step = 0.01, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float OlMaxDepth { get; set; } = 0.5f;

    /// <summary>0.7.6: lines on thin things (grass, twigs) at this share of the strength.</summary>
    [Setting(Strings.En.OlThin, Hint = Strings.En.OlThinHint, Min = 0, Max = 1, Step = 0.05, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float OlThin { get; set; } = 0.4f;

    /// <summary>0.7.6: anti-aliased lines (the four nearest depth pixels, bilinear). Not an Ol* key: the player's choice, not the look's.</summary>
    [Setting(Strings.En.OutlineSmooth, Hint = Strings.En.OutlineSmoothHint, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public bool OutlineSmooth { get; set; } = true;

    [Setting(Strings.En.OlDebug, Hint = Strings.En.OlDebugHint, SubGroup = Strings.En.OutlineGroup, VisibleWhen = nameof(OutlineOn), Tab = GraphicsTab.PostFx, Look = true)]
    public bool OlDebug { get; set; }

    // ---- Retro / Pixel look ----------------------------------------------------------------------------------------------------------------
    /// <summary>The look (Off = Meitou's picture untouched; Custom = the sliders as they are).</summary>
    [Setting(Strings.En.LookLabel, Hint = Strings.En.LookHint, Options = ["Off", "PZA Pixel - 1", "PZA Pixel - 2", "PZA Pixel - 3",
        "PZA Pixel - 1 Night", "PZA - PS1 Main", "PZA PS1 - Standard",
        "PZA PS1 - CRT", "PZA Soft 240 - Standard", "PZA Diorama - Pixel", "PZA Pixel - Desert 8", "PZA Pixel - Desert 32",
        "PZA Pixel - Desert Night", "PZA Game Boy", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Look { get; set; } = "Off";

    public bool PixelOn => Look != Looks.Off;

    [Setting(Strings.En.PxSize, Hint = Strings.En.PxSizeHint, Min = 1, Max = 16, Step = 0.01, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float PxSize { get; set; } = 4.09f;

    [Setting(Strings.En.PxPalette, Hint = Strings.En.PxPaletteHint, Options = ["Desert 16", "LEAF 2-bit", "Full colour", "PS1 15-bit", "N64 16-bit",
        "8-bit 3-3-2", "Desert 8", "Desert 32", "Desert Night 16", "Game Boy"], SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public string PxPalette { get; set; } = "Desert 16";

    [Setting(Strings.En.PxLevels, Hint = Strings.En.PxLevelsHint, Min = 2, Max = 32, Step = 1, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public int PxLevels { get; set; } = 6;

    [Setting(Strings.En.PxDither, Hint = Strings.En.PxDitherHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float PxDither { get; set; } = 0.6f;

    [Setting(Strings.En.PxDitherMode, Hint = Strings.En.PxDitherModeHint, Options = ["Bayer 4x4", "Bayer 8x8", "IGN", "Blue Noise"], SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public string PxDitherMode { get; set; } = "Bayer 4x4";

    [Setting(Strings.En.PxContrast, Hint = Strings.En.PxContrastHint, Min = 0.5, Max = 2, Step = 0.01, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float PxContrast { get; set; } = 1.15f;

    [Setting(Strings.En.PxShadowLift, Hint = Strings.En.PxShadowLiftHint, Min = 0, Max = 1, Step = 0.002, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float PxShadowLift { get; set; }

    [Setting(Strings.En.PxLiftNight, Hint = Strings.En.PxLiftNightHint, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public bool PxLiftNight { get; set; } = true;

    [Setting(Strings.En.PxHighlightHold, Hint = Strings.En.PxHighlightHoldHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float PxHighlightHold { get; set; }

    [Setting(Strings.En.PxScanlines, Hint = Strings.En.PxScanlinesHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float PxScanlines { get; set; }

    [Setting(Strings.En.PxCrtSoft, Hint = Strings.En.PxCrtSoftHint, Min = 0, Max = 1, Step = 0.005, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float PxCrtSoft { get; set; }

    [Setting(Strings.En.PxBleed, Hint = Strings.En.PxBleedHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float PxBleed { get; set; }

    [Setting(Strings.En.PxSampling, Hint = Strings.En.PxSamplingHint, Options = ["Centre", "Cell average"], SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public string PxSampling { get; set; } = "Centre";

    [Setting(Strings.En.PxNative, Hint = Strings.En.PxNativeHint, Options = ["Off", "224 lines", "240 lines", "480 lines", "144 lines"], SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public string PxNative { get; set; } = "Off";

    [Setting(Strings.En.PxKeepBlack, Hint = Strings.En.PxKeepBlackHint, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public bool PxKeepBlack { get; set; } = true;

    [Setting(Strings.En.Strength, Hint = Strings.En.PxStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.PixelGroup, VisibleWhen = nameof(PixelOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float PxStrength { get; set; } = 1f;

    // ---- Tilt-Shift ------------------------------------------------------------------------------------------------------------------------
    /// <summary>Tilt-Shift, before the look (as in Dust: Tilt-Shift 205, Pixel Art 215). Off = none.</summary>
    [Setting(Strings.En.TiltLabel, Hint = Strings.En.TiltHint, Options = ["Off", "PZA Miniature", "PZA HD-2D", "PZA Diorama", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string TiltShift { get; set; } = "Off";

    public bool TiltOn => TiltShift != Looks.Off;

    [Setting(Strings.En.TsWidth, Hint = Strings.En.TsWidthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsWidth { get; set; } = 0.3f;

    [Setting(Strings.En.TsFalloff, Hint = Strings.En.TsFalloffHint, Min = 0.01, Max = 1, Step = 0.01, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsFalloff { get; set; } = 0.3f;

    [Setting(Strings.En.TsBlur, Hint = Strings.En.TsBlurHint, Min = 0, Max = 20, Step = 0.5, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsBlur { get; set; } = 9f;

    [Setting(Strings.En.TsTop, Hint = Strings.En.TsTopHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsTop { get; set; } = 1f;

    [Setting(Strings.En.TsBottom, Hint = Strings.En.TsBottomHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsBottom { get; set; } = 0.85f;

    [Setting(Strings.En.TsUpright, Hint = Strings.En.TsUprightHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsUpright { get; set; } = 1f;

    [Setting(Strings.En.TsCentre, Hint = Strings.En.TsCentreHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsCentre { get; set; } = 0.45f;

    [Setting(Strings.En.TsSaturation, Hint = Strings.En.TsSaturationHint, Min = 0, Max = 2, Step = 0.01, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsSaturation { get; set; } = 1.12f;

    [Setting(Strings.En.TsContrast, Hint = Strings.En.TsContrastHint, Min = 0.5, Max = 2, Step = 0.01, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsContrast { get; set; } = 1f;

    [Setting(Strings.En.Strength, Hint = Strings.En.TsStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TiltGroup, VisibleWhen = nameof(TiltOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TsStrength { get; set; } = 1f;

    // ---- Fisheye ---------------------------------------------------------------------------------------------------------------------------
    /// <summary>0.3.0: Fisheye, between Tilt-Shift and the look (as in Dust: Tilt-Shift 205, Fisheye 207, Pixel Art 215). Off = none.</summary>
    [Setting(Strings.En.FisheyeLabel, Hint = Strings.En.FisheyeHint, Options = ["Off", "PZA Fisheye", "PZA Fisheye - Round", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Fisheye { get; set; } = "Off";

    public bool FisheyeOn => Fisheye != Looks.Off;

    [Setting(Strings.En.Strength, Hint = Strings.En.FeStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.FisheyeGroup, VisibleWhen = nameof(FisheyeOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float FeStrength { get; set; } = 1f;

    [Setting(Strings.En.FeFit, Hint = Strings.En.FeFitHint, Options = ["Fill", "Full width"], SubGroup = Strings.En.FisheyeGroup, VisibleWhen = nameof(FisheyeOn), Tab = GraphicsTab.PostFx, Look = true)]
    public string FeFit { get; set; } = "Fill";

    [Setting(Strings.En.FeEdgeDark, Hint = Strings.En.FeEdgeDarkHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.FisheyeGroup, VisibleWhen = nameof(FisheyeOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float FeEdgeDark { get; set; } = 0.25f;

    // ---- Kuwahara (0.5.0) ----
    /// <summary>0.5.0: PZA Kuwahara, the painted look (non-linear smoothing that keeps edges). Off = none.</summary>
    [Setting(Strings.En.KuwaharaLabel, Hint = Strings.En.KuwaharaHint, Options = ["Off", "PZA Kuwahara - Default", "PZA Kuwahara - Painted Miniature",
        "PZA Kuwahara - Soft", "PZA Kuwahara - Heavy", "PZA Kuwahara - Anisotropic", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Kuwahara { get; set; } = "Off";

    public bool KuwaharaOn => Kuwahara != Looks.Off;

    [Setting(Strings.En.KwRadius, Hint = Strings.En.KwRadiusHint, Min = 1, Max = 8, Step = 0.5, SubGroup = Strings.En.KwGroup, VisibleWhen = nameof(KuwaharaOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float KwRadius { get; set; } = 5f;

    [Setting(Strings.En.KwSharpness, Hint = Strings.En.KwSharpnessHint, Min = 1, Max = 16, Step = 0.5, SubGroup = Strings.En.KwGroup, VisibleWhen = nameof(KuwaharaOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float KwSharpness { get; set; } = 10f;

    [Setting(Strings.En.KwAnisotropy, Hint = Strings.En.KwAnisotropyHint, Min = 0, Max = 1, Step = 0.05, SubGroup = Strings.En.KwGroup, VisibleWhen = nameof(KuwaharaOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float KwAnisotropy { get; set; } = 0f;

    [Setting(Strings.En.Strength, Hint = Strings.En.KwStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.KwGroup, VisibleWhen = nameof(KuwaharaOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float KwStrength { get; set; } = 1f;

    // ---- N64 (0.5.0) ----
    /// <summary>0.5.0: PZA N64, fog in the scene's own colour and colour strength. Off = none.</summary>
    [Setting(Strings.En.N64Label, Hint = Strings.En.N64Hint, Options = ["Off", "PZA N64 - Default", "PZA N64 - Soft 240", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string N64 { get; set; } = "Off";

    public bool N64On => N64 != Looks.Off;

    [Setting(Strings.En.NfFogStart, Hint = Strings.En.NfFogStartHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NfGroup, VisibleWhen = nameof(N64On), Tab = GraphicsTab.PostFx, Look = true)]
    public float NfFogStart { get; set; } = 0.01f;

    [Setting(Strings.En.NfFogEnd, Hint = Strings.En.NfFogEndHint, Min = 0.01, Max = 1, Step = 0.01, SubGroup = Strings.En.NfGroup, VisibleWhen = nameof(N64On), Tab = GraphicsTab.PostFx, Look = true)]
    public float NfFogEnd { get; set; } = 0.12f;

    [Setting(Strings.En.NfFogAmount, Hint = Strings.En.NfFogAmountHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NfGroup, VisibleWhen = nameof(N64On), Tab = GraphicsTab.PostFx, Look = true)]
    public float NfFogAmount { get; set; } = 0.65f;

    [Setting(Strings.En.NfFogSky, Hint = Strings.En.NfFogSkyHint, SubGroup = Strings.En.NfGroup, VisibleWhen = nameof(N64On), Tab = GraphicsTab.PostFx, Look = true)]
    public bool NfFogSky { get; set; }

    [Setting(Strings.En.NfTintR, Hint = Strings.En.NfTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NfGroup, VisibleWhen = nameof(N64On), Tab = GraphicsTab.PostFx, Look = true)]
    public float NfTintR { get; set; } = 1f;

    [Setting(Strings.En.NfTintG, Hint = Strings.En.NfTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NfGroup, VisibleWhen = nameof(N64On), Tab = GraphicsTab.PostFx, Look = true)]
    public float NfTintG { get; set; } = 0.96f;

    [Setting(Strings.En.NfTintB, Hint = Strings.En.NfTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NfGroup, VisibleWhen = nameof(N64On), Tab = GraphicsTab.PostFx, Look = true)]
    public float NfTintB { get; set; } = 0.9f;

    [Setting(Strings.En.NfSaturation, Hint = Strings.En.NfSaturationHint, Min = 0, Max = 2, Step = 0.01, SubGroup = Strings.En.NfGroup, VisibleWhen = nameof(N64On), Tab = GraphicsTab.PostFx, Look = true)]
    public float NfSaturation { get; set; } = 1.15f;

    [Setting(Strings.En.Strength, Hint = Strings.En.NfStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NfGroup, VisibleWhen = nameof(N64On), Tab = GraphicsTab.PostFx, Look = true)]
    public float NfStrength { get; set; } = 1f;

    // ---- Toon (0.5.0) ----
    /// <summary>0.5.0: PZA Toon, the light banded inside Meitou's lighting (ToonPatch). Frozen at the game's start. Off = none.</summary>
    [Setting(Strings.En.ToonLabel, Hint = Strings.En.ToonHint, Options = ["Off", "PZA Toon - Default", "PZA Toon - Kenshi", "PZA Toon - 1", "PZA Toon - Kenshi 3-Band",
        "PZA Toon - Cel", "PZA Toon - Anime", "PZA Toon - Wind Waker", "PZA PS1 - Toon", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Toon { get; set; } = "Off";

    public bool ToonOn => Toon != Looks.Off;

    [Setting(Strings.En.Strength, Hint = Strings.En.TnStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnStrength { get; set; } = 1f;

    [Setting(Strings.En.TnAutoLight, Hint = Strings.En.TnAutoLightHint, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public bool TnAutoLight { get; set; } = true;

    [Setting(Strings.En.TnLightRef, Hint = Strings.En.TnLightRefHint, Min = 0.1, Max = 4, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnLightRef { get; set; } = 1f;

    [Setting(Strings.En.TnShadowEdge, Hint = Strings.En.TnShadowEdgeHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnShadowEdge { get; set; } = 0.45f;

    [Setting(Strings.En.TnHighEdge, Hint = Strings.En.TnHighEdgeHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnHighEdge { get; set; } = 0.75f;

    [Setting(Strings.En.TnSoftness, Hint = Strings.En.TnSoftnessHint, Min = 0, Max = 0.25, Step = 0.001, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnSoftness { get; set; } = 0.008f;

    [Setting(Strings.En.TnShadowLevel, Hint = Strings.En.TnLevelHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnShadowLevel { get; set; } = 0.22f;

    [Setting(Strings.En.TnMidLevel, Hint = Strings.En.TnLevelHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnMidLevel { get; set; } = 0.5f;

    [Setting(Strings.En.TnLitLevel, Hint = Strings.En.TnLevelHint, Min = 0.05, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnLitLevel { get; set; } = 0.75f;

    [Setting(Strings.En.TnTintR, Hint = Strings.En.TnTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnTintR { get; set; } = 0.72f;

    [Setting(Strings.En.TnTintG, Hint = Strings.En.TnTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnTintG { get; set; } = 0.6f;

    [Setting(Strings.En.TnTintB, Hint = Strings.En.TnTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnTintB { get; set; } = 0.8f;

    [Setting(Strings.En.TnTintAmount, Hint = Strings.En.TnTintAmountHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnTintAmount { get; set; } = 0.7f;

    [Setting(Strings.En.TnRim, Hint = Strings.En.TnRimHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnRim { get; set; } = 0.35f;

    [Setting(Strings.En.TnRimR, Hint = Strings.En.TnRimColourHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnRimR { get; set; } = 1f;

    [Setting(Strings.En.TnRimG, Hint = Strings.En.TnRimColourHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnRimG { get; set; } = 0.8f;

    [Setting(Strings.En.TnRimB, Hint = Strings.En.TnRimColourHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnRimB { get; set; } = 0.55f;

    [Setting(Strings.En.TnSaturation, Hint = Strings.En.TnSaturationHint, Min = 0, Max = 2, Step = 0.01, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float TnSaturation { get; set; } = 1.15f;

    /// <summary>0.8.0: Character-aware cel material stylization on Meitou 0.25.0's CharacterSurface hook (flattens glossy glare and boosts character colour pop).</summary>
    [Setting(Strings.En.ToonCharPop, Hint = Strings.En.ToonCharPopHint, SubGroup = Strings.En.TnGroup, VisibleWhen = nameof(ToonOn), Tab = GraphicsTab.PostFx, Look = true)]
    public bool ToonCharPop { get; set; }

    // ---- Combo (0.6.0) ----
    /// <summary>0.6.0: one pick for several effects. Picking a combo sets the other lists; changing any of them afterwards shows Custom.</summary>
    [Setting(Strings.En.ComboLabel, Hint = Strings.En.ComboHint, Options = ["Off", "PZA Combo - Painted Miniature", "PZA Combo - Ink Miniature",
        "PZA Combo - Retro Cel", "PZA Combo - CRT Anime", "PZA Combo - Soft 240 Toon", "PZA Combo - 16-Bit Miniature", "PZA Combo - HD-2D",
        "PZA Combo - Diorama", "PZA Combo - Film Noir", "PZA Combo - Comic Book", "PZA Combo - Handheld", "PZA Combo - Found Footage", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Combo { get; set; } = "Off";

    // ---- 35mm HDR Film Halation (0.9.0) ----
    [Setting(Strings.En.HalationLabel, Hint = Strings.En.HalationHint, Options = ["Off", "PZA Halation - 35mm Subtle",
        "PZA Halation - CineStill 800T", "PZA Halation - Dreamy Anamorphic", "PZA Halation - Desert Sun", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Halation { get; set; } = "Off";

    public bool HalationOn => Halation != Looks.Off;

    [Setting(Strings.En.HlThreshold, Hint = Strings.En.HlThresholdHint, Min = 0.2, Max = 4, Step = 0.05, SubGroup = Strings.En.HlGroup, VisibleWhen = nameof(HalationOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HlThreshold { get; set; } = 1.15f;

    [Setting(Strings.En.HlRadius, Hint = Strings.En.HlRadiusHint, Min = 4, Max = 40, Step = 1, SubGroup = Strings.En.HlGroup, VisibleWhen = nameof(HalationOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HlRadius { get; set; } = 16f;

    [Setting(Strings.En.HlRed, Hint = Strings.En.HlTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.HlGroup, VisibleWhen = nameof(HalationOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HlRed { get; set; } = 1f;

    [Setting(Strings.En.HlGreen, Hint = Strings.En.HlTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.HlGroup, VisibleWhen = nameof(HalationOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HlGreen { get; set; } = 0.24f;

    [Setting(Strings.En.HlBlue, Hint = Strings.En.HlTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.HlGroup, VisibleWhen = nameof(HalationOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HlBlue { get; set; } = 0.04f;

    [Setting(Strings.En.Strength, Hint = Strings.En.HlStrengthHint, Min = 0, Max = 2, Step = 0.05, SubGroup = Strings.En.HlGroup, VisibleWhen = nameof(HalationOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HlStrength { get; set; } = 0.55f;

    // ---- Color LUT (0.9.0) ----
    [Setting(Strings.En.LutLabel, Hint = Strings.En.LutHint, Options = ["Off", "PZA LUT - Kodak Desert", "PZA LUT - Bleach Bypass",
        "PZA LUT - Technicolor 2-Strip", "PZA LUT - Stalker Overcast", "PZA LUT - Cyberpunk Neon", "PZA LUT - Fuji Velvia",
        "PZA LUT - Amber Night", "PZA LUT - Thermal", "PZA LUT - Custom (.png)", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Lut { get; set; } = "Off";

    public bool LutOn => Lut != Looks.Off;

    [Setting(Strings.En.LtPreset, Hint = Strings.En.LtPresetHint, Options = ["Kodak Desert", "Bleach Bypass", "Technicolor 2-Strip",
        "Stalker Overcast", "Cyberpunk Neon", "Fuji Velvia", "Amber Night", "Thermal", "Custom (.png)"], SubGroup = Strings.En.LtGroup, VisibleWhen = nameof(LutOn), Tab = GraphicsTab.PostFx, Look = true)]
    public string LtPreset { get; set; } = "Kodak Desert";

    [Setting(Strings.En.LtTemp, Hint = Strings.En.LtTempHint, Min = -1, Max = 1, Step = 0.02, SubGroup = Strings.En.LtGroup, VisibleWhen = nameof(LutOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float LtTemp { get; set; } = 0f;

    [Setting(Strings.En.LtSat, Hint = Strings.En.LtSatHint, Min = 0, Max = 2, Step = 0.02, SubGroup = Strings.En.LtGroup, VisibleWhen = nameof(LutOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float LtSat { get; set; } = 1f;

    [Setting(Strings.En.Strength, Hint = Strings.En.LtStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.LtGroup, VisibleWhen = nameof(LutOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float LtStrength { get; set; } = 1f;

    // ---- Noir (0.6.0) ----
    [Setting(Strings.En.NoirLabel, Hint = Strings.En.NoirHint, Options = ["Off", "PZA Noir - Default", "PZA Noir - Sin City", "PZA Noir - Silver Screen", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Noir { get; set; } = "Off";

    public bool NoirOn => Noir != Looks.Off;

    [Setting(Strings.En.NrContrast, Hint = Strings.En.NrContrastHint, Min = 0.5, Max = 2.5, Step = 0.05, SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float NrContrast { get; set; } = 1.45f;

    [Setting(Strings.En.NrCrush, Hint = Strings.En.NrCrushHint, Min = 0, Max = 0.5, Step = 0.01, SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float NrCrush { get; set; } = 0.08f;

    [Setting(Strings.En.NrTintR, Hint = Strings.En.NrTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float NrTintR { get; set; } = 0.85f;

    [Setting(Strings.En.NrTintG, Hint = Strings.En.NrTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float NrTintG { get; set; } = 0.9f;

    [Setting(Strings.En.NrTintB, Hint = Strings.En.NrTintHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float NrTintB { get; set; } = 1f;

    [Setting(Strings.En.NrTintAmount, Hint = Strings.En.NrTintAmountHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float NrTintAmount { get; set; } = 0.2f;

    [Setting(Strings.En.NrKeep, Hint = Strings.En.NrKeepHint, Options = ["None", "Red", "Amber", "Green", "Blue"], SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public string NrKeep { get; set; } = "None";

    [Setting(Strings.En.NrKeepAmount, Hint = Strings.En.NrKeepAmountHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float NrKeepAmount { get; set; } = 0f;

    [Setting(Strings.En.NrEdge, Hint = Strings.En.NrEdgeHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float NrEdge { get; set; } = 0.4f;

    [Setting(Strings.En.Strength, Hint = Strings.En.NrStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.NrGroup, VisibleWhen = nameof(NoirOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float NrStrength { get; set; } = 1f;

    // ---- Halftone (0.6.0) ----
    [Setting(Strings.En.HalftoneLabel, Hint = Strings.En.HalftoneHint, Options = ["Off", "PZA Halftone - Default", "PZA Halftone - Newspaper", "PZA Halftone - Pop Art", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Halftone { get; set; } = "Off";

    public bool HalftoneOn => Halftone != Looks.Off;

    [Setting(Strings.En.HtDotSize, Hint = Strings.En.HtDotSizeHint, Min = 2, Max = 16, Step = 0.5, SubGroup = Strings.En.HtGroup, VisibleWhen = nameof(HalftoneOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HtDotSize { get; set; } = 6f;

    [Setting(Strings.En.HtAngle, Hint = Strings.En.HtAngleHint, Min = 0, Max = 90, Step = 1, SubGroup = Strings.En.HtGroup, VisibleWhen = nameof(HalftoneOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HtAngle { get; set; } = 45f;

    [Setting(Strings.En.HtThreshold, Hint = Strings.En.HtThresholdHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.HtGroup, VisibleWhen = nameof(HalftoneOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HtThreshold { get; set; } = 0.55f;

    [Setting(Strings.En.HtPaper, Hint = Strings.En.HtPaperHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.HtGroup, VisibleWhen = nameof(HalftoneOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HtPaper { get; set; } = 0f;

    [Setting(Strings.En.HtInkR, Hint = Strings.En.HtInkHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.HtGroup, VisibleWhen = nameof(HalftoneOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HtInkR { get; set; } = 0.08f;

    [Setting(Strings.En.HtInkG, Hint = Strings.En.HtInkHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.HtGroup, VisibleWhen = nameof(HalftoneOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HtInkG { get; set; } = 0.06f;

    [Setting(Strings.En.HtInkB, Hint = Strings.En.HtInkHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.HtGroup, VisibleWhen = nameof(HalftoneOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HtInkB { get; set; } = 0.07f;

    [Setting(Strings.En.HtColour, Hint = Strings.En.HtColourHint, SubGroup = Strings.En.HtGroup, VisibleWhen = nameof(HalftoneOn), Tab = GraphicsTab.PostFx, Look = true)]
    public bool HtColour { get; set; }

    [Setting(Strings.En.Strength, Hint = Strings.En.HtStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.HtGroup, VisibleWhen = nameof(HalftoneOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float HtStrength { get; set; } = 0.9f;

    // ---- Screen (0.6.0) ----
    [Setting(Strings.En.ScreenLabel, Hint = Strings.En.ScreenHint, Options = ["Off", "PZA Screen - Default", "PZA Screen - CRT Phosphor",
        "PZA Screen - Chromatic Aberration", "PZA Screen - Chromatic Aberration Strong", "PZA Screen - VHS", "PZA Screen - VHS Worn", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Screen { get; set; } = "Off";

    public bool ScreenOn => Screen != Looks.Off;

    [Setting(Strings.En.ScFringe, Hint = Strings.En.ScFringeHint, Min = 0, Max = 0.01, Step = 0.0005, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScFringe { get; set; } = 0.0015f;

    [Setting(Strings.En.ScWobble, Hint = Strings.En.ScWobbleHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScWobble { get; set; } = 0.35f;

    [Setting(Strings.En.ScRoll, Hint = Strings.En.ScRollHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScRoll { get; set; } = 0.15f;

    [Setting(Strings.En.ScFlicker, Hint = Strings.En.ScFlickerHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScFlicker { get; set; } = 0.25f;

    [Setting(Strings.En.ScTracking, Hint = Strings.En.ScTrackingHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScTracking { get; set; } = 0f;

    [Setting(Strings.En.ScNoise, Hint = Strings.En.ScNoiseHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScNoise { get; set; } = 0.08f;

    [Setting(Strings.En.ScBleed, Hint = Strings.En.ScBleedHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScBleed { get; set; } = 0f;

    [Setting(Strings.En.ScSoften, Hint = Strings.En.ScSoftenHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScSoften { get; set; } = 0.15f;

    [Setting(Strings.En.ScPhosphor, Hint = Strings.En.ScPhosphorHint, Min = 0, Max = 1, Step = 0.05, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScPhosphor { get; set; } = 0f;

    [Setting(Strings.En.Strength, Hint = Strings.En.ScStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.ScGroup, VisibleWhen = nameof(ScreenOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float ScStrength { get; set; } = 1f;

    // ---- Meitou look (0.7.3 / 0.8.0) ----
    /// <summary>0.7.3 / 0.8.0: Meitou's own picture settings laid over the player's through ModContext.Graphics. Off = the player's own.</summary>
    [Setting(Strings.En.MeitouLookLabel, Hint = Strings.En.MeitouLookHint, Options = ["Off", "PZA Meitou - Clean", "PZA Meitou - Retro",
        "PZA Meitou - Realistic", "PZA Meitou - Cinematic", "PZA Meitou - Film", "PZA Meitou - Night"], Tab = GraphicsTab.PostFx, Look = true)]
    public string MeitouLook { get; set; } = "Off";

    public bool MeitouGraphics => MeitouLetterbox.Active;

    // ---- Letterbox (0.6.3 / 0.8.0) ----
    [Setting(Strings.En.LetterboxLabel, Hint = Strings.En.LetterboxHint, Options = ["Off", "PZA Letterbox - 2.39:1 Cinema",
        "PZA Letterbox - 2.00:1 Univisium", "PZA Letterbox - 1.85:1 Widescreen", "PZA Letterbox - Soft", "Custom"], Tab = GraphicsTab.PostFx, Look = true)]
    public string Letterbox { get; set; } = "Off";

    public bool LetterboxOn => Letterbox != Looks.Off;

    /// <summary>0.8.0: Meitou 0.25.0 always draws its own crisp bars via ModContext.Graphics.</summary>
    public bool LbOwnBars => false;

    [Setting(Strings.En.LbAspect, Hint = Strings.En.LbAspectHint, Min = 1.33, Max = 2.76, Step = 0.01, SubGroup = Strings.En.LbGroup, VisibleWhen = nameof(LetterboxOn), Tab = GraphicsTab.PostFx, Look = true)]
    public float LbAspect { get; set; } = 2.39f;

    [Setting(Strings.En.LbSoftness, Hint = Strings.En.LbSoftnessHint, Min = 0, Max = 0.15, Step = 0.005, SubGroup = Strings.En.LbGroup, VisibleWhen = nameof(LbOwnBars), Tab = GraphicsTab.PostFx, Look = true)]
    public float LbSoftness { get; set; } = 0f;

    [Setting(Strings.En.Strength, Hint = Strings.En.LbStrengthHint, Min = 0, Max = 1, Step = 0.01, SubGroup = Strings.En.LbGroup, VisibleWhen = nameof(LbOwnBars), Tab = GraphicsTab.PostFx, Look = true)]
    public float LbStrength { get; set; } = 1f;

    /// <summary>auto = the game's language.</summary>
    [Setting(Strings.En.LangLabel, Hint = Strings.En.LangHint, Options = ["auto", "en", "ru", "zh", "ja"], Tab = GraphicsTab.PostFx)]
    public string Language { get; set; } = "auto";
}

