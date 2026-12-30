// PZA's Post-FX for Meitou (0.8.0). Author: PZA. Licence: GPLv3 or later.
// Runs on Meitou 0.25.0+'s official ModContext.AddPostPass(PostPass) pipeline (zero Harmony patches, zero internal PostProcess reflection):
//   PostStage.Scene   (linear HDR, before bloom / tone map / AA):
//     100  N64 Fog     — distance fog in the scene's colour, preserves HDR highlights
//     200  Kuwahara    — painted brushwork (compressed-luma variance for HDR safety)
//     300  Outline     — silhouettes & creases with guaranteed Meitou surface normals (uNormal + PostPass.NormalGlsl), even with GI/SSR OFF
//   PostStage.Picture (finished LDR picture, after upscaler / AA, before UI):
//     100  Tilt-Shift  — depth-based miniature / HD-2D / diorama blur
//     200  Fisheye     — lens distortion
//     300  Noir        — black & white / selective hue
//     400  Halftone    — comic / newspaper / pop art dots
//     500..509 Pixel   — one PostPass per palette (preserves the 0.7.4 AMD RX 6800 XT fix: only active palette compiles & runs)
//     600  Screen      — CRT wiggle / lens fringe / VHS tape, drawn last
// Letterbox is driven directly through ModContext.Graphics (MeitouLetterbox.cs), so Meitou draws its own bars once.
using System.Numerics;
using System.Reflection;
using HarmonyLib;
using Meitou.Game.Rendering.Post;
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public static class PixelPass
{
    public static readonly LooksSettings Settings = new();
    static LooksSettings? s_heldSettings;

    /// <summary>0.9.3: The settings drawn on screen (the player's saved <see cref="Settings"/> unless another mod holds a transient override through <see cref="LooksApi.Hold"/>).</summary>
    public static LooksSettings Effective => s_heldSettings ?? Settings;

    internal static void SetHeld(LooksSettings? held)
    {
        s_heldSettings = held;
        SyncEnabled();
    }

    /// <summary>0.8.0: Master bypass (e.g. console `postfx off` / `postfx on`) without losing the player's chosen presets.</summary>
    public static bool Bypass { get; set; }

    /// <summary>Registered PostPass handles (for offline check, fuzzers, and console status).</summary>
    public static IReadOnlyList<PostPass> Passes => s_passes;

    static readonly List<PostPass> s_passes = [];
    static PostPass? s_halation, s_n64, s_kw, s_outline, s_tilt, s_fish, s_lut, s_noir, s_ht, s_screen;
    static readonly PostPass?[] s_pixels = new PostPass?[PixelShader.PaletteCount];
    static readonly bool[] s_paletteArmed = new bool[PixelShader.PaletteCount];
    static readonly HashSet<string> s_faultLogged = new(StringComparer.Ordinal);
    static string? s_lastChoice;
    static bool s_hdrLogged;
    static int s_armedAt;
    static FieldInfo? s_fHost, s_fGpu, s_fPost;
    static bool s_fieldsLooked;
    static PostProcess? s_post;

    // 0.8.3: Pre-upscale hook so Outline/N64/Kuwahara run on render-res _sceneColour BEFORE DLSS/FSR/TAA.
    // This makes _sceneColour, uDepth, and uNormal 100% co-located (same res + same Halton jitter phase)
    // and lets DLSS/FSR/TAA temporally anti-alias and stabilize every outline pixel natively.
    static bool s_preUpscalePatched;
    static FieldInfo? s_fSceneColour, s_fModPasses, s_fRunnerPasses;
    static PropertyInfo? s_pModPassesAll;
    static MethodInfo? s_mRunScenePasses;
    static bool s_inPreUpscale;
    static bool s_preUpscaleRan;
    static bool s_preUpscaleFaultLogged;
    static readonly List<PostPass> s_pausedOtherScenePasses = [];

    static void CapturePostProcess(ModFrame frame)
    {
        try
        {
            const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            if (!s_fieldsLooked)
            {
                s_fieldsLooked = true;
                s_fHost = typeof(ModFrame).GetField("_host", Any);
            }
            var host = s_fHost?.GetValue(frame);
            if (host is null) { s_post = null; return; }
            s_fGpu ??= host.GetType().GetField("Gpu", Any);
            var gpu = s_fGpu?.GetValue(host);
            if (gpu is null) { s_post = null; return; }
            s_fPost ??= gpu.GetType().GetField("Post", Any);
            s_post = s_fPost?.GetValue(gpu) as PostProcess;
        }
        catch { s_post = null; }
    }

    static void InstallPreUpscaleHook(Action<string> log)
    {
        if (s_preUpscalePatched) return;
        s_preUpscalePatched = true;
        try
        {
            const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var pp = typeof(PostProcess);
            var runUpscale = pp.GetMethod("RunUpscale", Any, null, Type.EmptyTypes, null);
            var runScene = pp.GetMethod("RunScenePasses", Any);
            var sceneCol = pp.GetField("_sceneColour", Any);
            if (runUpscale is null || runScene is null || sceneCol is null)
            {
                log("pre-upscale hook skipped (older Meitou without RunUpscale); using jitter-offset fallback");
                return;
            }
            s_fSceneColour = sceneCol;
            s_fModPasses = pp.GetField("_modPasses", Any);
            s_mRunScenePasses = runScene;
            var h = new Harmony("pza.looks.preupscale");
            h.Patch(runUpscale,
                prefix: new HarmonyMethod(typeof(PixelPass), nameof(BeforeRunUpscale)),
                finalizer: new HarmonyMethod(typeof(PixelPass), nameof(AfterRunUpscale)));
            h.Patch(runScene,
                postfix: new HarmonyMethod(typeof(PixelPass), nameof(AfterRunScenePasses)));
            log("pre-upscale hook active: Scene passes (Outline/N64/Kuwahara) run before DLSS/FSR/TAA for temporal stability");
        }
        catch (Exception ex)
        {
            s_fSceneColour = null;
            s_mRunScenePasses = null;
            log("pre-upscale hook unavailable (" + ex.GetType().Name + "); using jitter-offset fallback");
        }
    }

    static bool HasActiveScenePass() =>
        !Bypass && (LookValues.Halation(Effective) is not null
            || LookValues.N64(Effective) is not null
            || LookValues.Kuwahara(Effective) is not null
            || LookValues.Outline(Effective) is not null);

    static void BeforeRunUpscale(object __instance, out object? __state)
    {
        __state = null;
        s_preUpscaleRan = false;
        if (s_fSceneColour is null || s_mRunScenePasses is null || !HasActiveScenePass()) return;
        var orig = s_fSceneColour.GetValue(__instance);
        if (orig is null) return;
        s_inPreUpscale = true;
        s_pausedOtherScenePasses.Clear();
        try
        {
            // Temporarily disable other mods' PostStage.Scene passes so they do not execute twice per frame
            // (once here pre-upscale and again in Meitou's normal RunScenePasses).
            if (s_fModPasses?.GetValue(__instance) is { } runner)
            {
                const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                s_fRunnerPasses ??= runner.GetType().GetField("_passes", Any);
                if (s_fRunnerPasses?.GetValue(runner) is { } modPasses)
                {
                    s_pModPassesAll ??= modPasses.GetType().GetProperty("All", Any);
                    if (s_pModPassesAll?.GetValue(modPasses) is IEnumerable<PostPass> all)
                    {
                        foreach (var p in all)
                        {
                            if (p.Stage == PostStage.Scene && p.Enabled && !s_passes.Contains(p))
                            {
                                p.Enabled = false;
                                s_pausedOtherScenePasses.Add(p);
                            }
                        }
                    }
                }
            }
            var next = s_mRunScenePasses.Invoke(__instance, [orig]);
            if (next is not null && !ReferenceEquals(next, orig))
            {
                __state = orig;
                s_fSceneColour.SetValue(__instance, next);
                s_preUpscaleRan = true;
            }
        }
        catch (Exception ex)
        {
            s_preUpscaleRan = false;
            if (!s_preUpscaleFaultLogged)
            {
                s_preUpscaleFaultLogged = true;
                Log.Line("pre-upscale Scene pass failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }
        finally
        {
            for (int i = 0; i < s_pausedOtherScenePasses.Count; i++)
                s_pausedOtherScenePasses[i].Enabled = true;
            s_pausedOtherScenePasses.Clear();
            s_inPreUpscale = false;
        }
    }

    static Exception? AfterRunUpscale(object __instance, object? __state, Exception? __exception)
    {
        if (__state is not null && s_fSceneColour is not null)
            s_fSceneColour.SetValue(__instance, __state);
        return __exception;
    }

    static void AfterRunScenePasses()
    {
        if (!s_inPreUpscale)
            s_preUpscaleRan = false;
    }

    public static int FramesDrawn { get; private set; }
    /// <summary>Test runs: PZA_LOOKS_TILT_DEBUG=1 shows Tilt-Shift's blur mask (black = sharp) instead of the picture.</summary>
    public static bool TiltMask;
    /// <summary>Test runs: PZA_LOOKS_OUTLINE_DEBUG=1 shows the Outline's lines alone (black on white).</summary>
    public static bool OutlineMask;

    /// <summary>Registers all Post-FX passes on Meitou 0.25.0's official PostPass pipeline.</summary>
    public static string Register(ModContext context)
    {
        s_passes.Clear();
        Array.Clear(s_pixels);
        Array.Clear(s_paletteArmed);
        s_faultLogged.Clear();
        s_lastChoice = null;
        s_hdrLogged = false;
        s_post = null;
        s_inPreUpscale = false;
        s_preUpscaleRan = false;
        context.AddFrame(CapturePostProcess);
        InstallPreUpscaleHook(context.Log);

        // ---- PostStage.Scene (linear HDR: 35mm halation -> fog -> paint -> crisp ink outlines on top of paint) ----
        s_halation = Add(context, new PostPass("pza.halation", HalationShader.Fragment)
        {
            Stage = PostStage.Scene,
            Order = 50,
            Prepare = PrepareHalation,
        });
        s_n64 = Add(context, new PostPass("pza.n64", N64Shader.Fragment(PostPass.DepthGlsl))
        {
            Stage = PostStage.Scene,
            Order = 100,
            Prepare = PrepareN64,
        });
        s_kw = Add(context, new PostPass("pza.kuwahara", KuwaharaShader.Fragment)
        {
            Stage = PostStage.Scene,
            Order = 200,
            Prepare = PrepareKuwahara,
        });
        s_outline = Add(context, new PostPass("pza.outline", OutlineShader.Fragment(PostPass.DepthGlsl, useSurface: true))
        {
            Stage = PostStage.Scene,
            Order = 300,
            Prepare = PrepareOutline,
        });

        // ---- PostStage.Picture (finished LDR picture, after upscaler/AA, before UI) ----
        s_tilt = Add(context, new PostPass("pza.tilt-shift", TiltShader.Fragment(PostPass.DepthGlsl))
        {
            Stage = PostStage.Picture,
            Order = 100,
            Prepare = PrepareTilt,
        });
        s_fish = Add(context, new PostPass("pza.fisheye", FisheyeShader.Fragment)
        {
            Stage = PostStage.Picture,
            Order = 200,
            Prepare = PrepareFisheye,
        });
        s_lut = Add(context, new PostPass("pza.lut", LutShader.Fragment)
        {
            Stage = PostStage.Picture,
            Order = 250,
            Prepare = PrepareLut,
        });
        s_noir = Add(context, new PostPass("pza.noir", NoirShader.Fragment)
        {
            Stage = PostStage.Picture,
            Order = 300,
            Prepare = PrepareNoir,
        });
        s_ht = Add(context, new PostPass("pza.halftone", HalftoneShader.Fragment)
        {
            Stage = PostStage.Picture,
            Order = 400,
            Prepare = PrepareHalftone,
        });
        for (int i = 0; i < PixelShader.PaletteCount; i++)
        {
            int palette = i;
            s_pixels[i] = Add(context, new PostPass($"pza.pixel.{i}", PixelShader.For(i))
            {
                Stage = PostStage.Picture,
                Order = 500 + i,
                Prepare = frame => PreparePixel(frame, palette),
            });
        }
        s_screen = Add(context, new PostPass("pza.screen", ScreenShader.Fragment)
        {
            Stage = PostStage.Picture,
            Order = 600,
            Prepare = PrepareScreen,
        });

        SyncEnabled();
        return $"registered {s_passes.Count} PostPass passes on ModContext.AddPostPass (4 Scene + {s_passes.Count - 4} Picture; pre-upscale hook {(s_mRunScenePasses is not null ? "active" : "inactive")})";
    }

    static PostPass Add(ModContext context, PostPass pass)
    {
        pass.Enabled = false;
        var added = context.AddPostPass(pass);
        s_passes.Add(added);
        return added;
    }

    /// <summary>Updates PostPass.Enabled flags from Settings &amp; Bypass so Meitou skips disabled passes (and only requests surface normals while Outline is on).</summary>
    public static void SyncEnabled()
    {
        bool active = !Bypass;
        var s = Effective;
        var hal = active ? LookValues.Halation(s) : null;
        var look = active ? LookValues.Pixel(s) : null;
        var tilt = active ? LookValues.Tilt(s) : null;
        var fish = active ? LookValues.Fisheye(s) : null;
        var lut = active ? LookValues.Lut(s) : null;
        var line = active ? LookValues.Outline(s) : null;
        var kw = active ? LookValues.Kuwahara(s) : null;
        var n64 = active ? LookValues.N64(s) : null;
        var noir = active ? LookValues.Noir(s) : null;
        var ht = active ? LookValues.Halftone(s) : null;
        var screen = active ? LookValues.Screen(s) : null;

        if (s_halation is not null) s_halation.Enabled = hal is not null;
        if (s_n64 is not null) s_n64.Enabled = n64 is not null;
        if (s_kw is not null) s_kw.Enabled = kw is not null;
        if (s_outline is not null) s_outline.Enabled = line is not null;
        if (s_tilt is not null) s_tilt.Enabled = tilt is not null;
        if (s_fish is not null) s_fish.Enabled = fish is not null;
        if (s_lut is not null) s_lut.Enabled = lut is not null;
        if (s_noir is not null) s_noir.Enabled = noir is not null;
        if (s_ht is not null) s_ht.Enabled = ht is not null;
        if (s_screen is not null) s_screen.Enabled = screen is not null;

        int activePalette = look is not null && look.Palette is >= 0 and < PixelShader.PaletteCount ? look.Palette : -1;
        for (int i = 0; i < s_pixels.Length; i++)
            if (s_pixels[i] is { } p) p.Enabled = i == activePalette;

        LogChoice(hal, look, tilt, fish, lut, line, kw, n64, noir, ht, screen);
        LogFaults();
    }

    static void LogFaults()
    {
        foreach (var p in s_passes)
            if (!string.IsNullOrEmpty(p.Fault) && s_faultLogged.Add(p.Name))
                Log.Line($"post pass '{p.Name}' faulted: {p.Fault}");
    }

    static void LogChoice(HalationLook? hal, PixelLook? look, TiltLook? tilt, FisheyeLook? fish, LutLook? lut, OutlineLook? line, KuwaharaLook? kw, N64Look? n64,
        NoirLook? noir, HalftoneLook? ht, ScreenLook? screen)
    {
        string choice = (Bypass ? "[BYPASS] " : "")
            + $"Halation '{hal?.Name ?? Looks.Off}', look '{look?.Name ?? Looks.Off}', Tilt-Shift '{tilt?.Name ?? Looks.Off}', Fisheye '{fish?.Name ?? Looks.Off}', "
            + $"LUT '{lut?.Name ?? Looks.Off}', Outline '{line?.Name ?? Looks.Off}', Kuwahara '{kw?.Name ?? Looks.Off}', N64 '{n64?.Name ?? Looks.Off}', "
            + $"Noir '{noir?.Name ?? Looks.Off}', Halftone '{ht?.Name ?? Looks.Off}', Screen '{screen?.Name ?? Looks.Off}'";
        if (choice == s_lastChoice) return;
        s_lastChoice = choice;
        Log.Line(choice);
    }

    static bool SkipSdrOnly(PostPassFrame frame)
    {
        if (!frame.Hdr) return false;
        if (!s_hdrLogged)
        {
            s_hdrLogged = true;
            Log.Line("HDR output is on: SDR-only Picture looks (Pixel/Noir/Halftone/Screen) stay off; Scene passes (Outline/N64/Kuwahara) remain active");
        }
        frame.Skip = true;
        return true;
    }

    static void MarkFrameDrawn()
    {
        if (SafeStart.Armed && FramesDrawn >= s_armedAt + 2) SafeStart.Disarm();
        FramesDrawn++;
    }

    static void PrepareHalation(PostPassFrame frame)
    {
        if (s_preUpscaleRan) { frame.Skip = true; return; }
        var h = Bypass ? null : LookValues.Halation(Effective);
        if (h is null || !frame.HasScene) { frame.Skip = true; return; }
        frame.Bind("uBlueNoise", BlueNoise.Texture);
        frame.Set("uThreshold", h.Threshold);
        frame.Set("uRadius", h.Radius);
        frame.Set("uTint", new Vector3(h.Red, h.Green, h.Blue));
        frame.Set("uStrength", h.Strength);
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        MarkFrameDrawn();
    }

    static void PrepareN64(PostPassFrame frame)
    {
        if (s_preUpscaleRan) { frame.Skip = true; return; }
        var f = Bypass ? null : LookValues.N64(Effective);
        if (f is null || !frame.HasScene) { frame.Skip = true; return; }
        frame.Set("uFogStart", f.FogStart * N64s.FarClip);
        frame.Set("uFogEnd", f.FogEnd * N64s.FarClip);
        frame.Set("uFogAmount", f.FogAmount);
        frame.Set("uSaturation", f.Saturation);
        frame.Set("uStrength", f.Strength);
        frame.Set("uTint", new Vector3(f.TintR, f.TintG, f.TintB));
        frame.Set("uFogSky", f.FogSky ? 1 : 0);
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        MarkFrameDrawn();
    }

    static void PrepareKuwahara(PostPassFrame frame)
    {
        if (s_preUpscaleRan) { frame.Skip = true; return; }
        var k = Bypass ? null : LookValues.Kuwahara(Effective);
        if (k is null) { frame.Skip = true; return; }
        frame.Set("uRadius", k.Radius);
        frame.Set("uSharpness", k.Sharpness);
        frame.Set("uStrength", k.Strength);
        frame.Set("uAnisotropy", k.Anisotropy);
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        MarkFrameDrawn();
    }

    static void PrepareOutline(PostPassFrame frame)
    {
        if (s_preUpscaleRan) { frame.Skip = true; return; }
        var o = Bypass ? null : LookValues.Outline(Effective);
        if (o is null || !frame.HasScene) { frame.Skip = true; return; }
        frame.Set("uHasNormals", frame.HasNormals ? 1 : 0);
        var jp = s_inPreUpscale ? Vector2.Zero : (s_post?.JitterPixels ?? Vector2.Zero);
        frame.Set("uJitterPx", new Vector2(jp.X, frame.TopDown ? -jp.Y : jp.Y));
        frame.Set("uDepthThr", o.Depth);
        frame.Set("uNormalThr", o.Normal);
        frame.Set("uThickness", o.Thickness);
        frame.Set("uScaleRes", Settings.OutlineScale ? 1f : 0f);
        frame.Set("uSmooth", Settings.OutlineSmooth ? 1f : 0f);
        frame.Set("uThin", o.Thin);
        frame.Set("uStrength", o.Strength);
        frame.Set("uMaxDepth", o.MaxDepth);
        frame.Set("uRefFar", OutlineShader.ReferenceFar);
        frame.Set("uTanHalfFov", FisheyePass.TanHalf(frame.FieldOfView));
        frame.Set("uAspect", frame.Aspect > 0 && float.IsFinite(frame.Aspect) ? frame.Aspect : 16f / 9f);
        frame.Set("uColour", new Vector3(o.Red, o.Green, o.Blue));
        frame.Set("uFlipY", frame.TopDown ? 0 : 1);
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        frame.Set("uDebug", (OutlineMask || o.Debug) ? 1 : 0);
        MarkFrameDrawn();
    }

    static void PrepareTilt(PostPassFrame frame)
    {
        var t = Bypass ? null : LookValues.Tilt(Effective);
        if (t is null || !frame.HasScene) { frame.Skip = true; return; }
        float pitch = TiltPass.PitchBelowHorizon(frame.View);
        var (n, gain) = TiltPass.Plane(pitch, t.Upright);
        float tan = FisheyePass.TanHalf(frame.FieldOfView);
        var cam = CameraFocusLink.ViewPoint(frame.View);
        frame.Set("uPivotXY", new Vector2(cam?.X ?? 0f, cam?.Y ?? 0f));
        frame.Set("uStrength", t.Strength);
        frame.Set("uFocusCentre", t.FocusCentre);
        frame.Set("uFocusWidth", t.FocusWidth);
        frame.Set("uFalloff", t.Falloff);
        frame.Set("uBlurPx", t.BlurPx);
        frame.Set("uTop", t.Top);
        frame.Set("uBottom", t.Bottom);
        frame.Set("uSaturation", t.Saturation);
        frame.Set("uContrast", t.Contrast);
        frame.Set("uPlaneN", n);
        frame.Set("uTanHalfFov", tan);
        frame.Set("uAspect", frame.Aspect > 0 && float.IsFinite(frame.Aspect) ? frame.Aspect : 16f / 9f);
        frame.Set("uGroundGain", gain);
        frame.Set("uPivotZ", cam?.Z ?? 0f);
        frame.Set("uFocusMode", 1);
        frame.Set("uFlipY", frame.TopDown ? 0 : 1);
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        frame.Set("uDebug", TiltMask ? 2 : 0);
        MarkFrameDrawn();
    }

    static void PrepareFisheye(PostPassFrame frame)
    {
        var f = Bypass ? null : LookValues.Fisheye(Effective);
        if (f is null) { frame.Skip = true; return; }
        frame.Set("uStrength", f.Strength);
        frame.Set("uTanHalfFov", FisheyePass.TanHalf(frame.FieldOfView));
        frame.Set("uAspect", frame.Aspect > 0 && float.IsFinite(frame.Aspect) ? frame.Aspect : 16f / 9f);
        frame.Set("uEdgeDark", f.EdgeDark);
        frame.Set("uFit", f.Fit);
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        MarkFrameDrawn();
    }

    static void PrepareLut(PostPassFrame frame)
    {
        var lt = Bypass ? null : LookValues.Lut(Effective);
        if (lt is null || SkipSdrOnly(frame)) { frame.Skip = true; return; }
        var (tex, size) = LutLibrary.Get(lt.LutId);
        frame.Bind("uLut", tex);
        frame.Bind("uBlueNoise", BlueNoise.Texture);
        frame.Set("uLutSize", (float)size);
        frame.Set("uTemp", lt.Temperature);
        frame.Set("uSat", lt.Saturation);
        frame.Set("uStrength", lt.Strength);
        frame.Set("uTime", ScreenPass.Clock(frame.Seconds));
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        MarkFrameDrawn();
    }

    static void PrepareNoir(PostPassFrame frame)
    {
        var n = Bypass ? null : LookValues.Noir(Effective);
        if (n is null || SkipSdrOnly(frame)) { frame.Skip = true; return; }
        frame.Bind("uBlueNoise", BlueNoise.Texture);
        frame.Set("uTime", ScreenPass.Clock(frame.Seconds));
        frame.Set("uContrast", n.Contrast);
        frame.Set("uCrush", n.Crush);
        frame.Set("uTintAmount", n.TintAmount);
        frame.Set("uKeepHue", NoirPass.KeepHue(n.Keep));
        frame.Set("uKeepAmount", n.KeepAmount);
        frame.Set("uEdge", n.Edge);
        frame.Set("uStrength", n.Strength);
        frame.Set("uTint", new Vector3(n.TintR, n.TintG, n.TintB));
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        MarkFrameDrawn();
    }

    static void PrepareHalftone(PostPassFrame frame)
    {
        var h = Bypass ? null : LookValues.Halftone(Effective);
        if (h is null || SkipSdrOnly(frame)) { frame.Skip = true; return; }
        frame.Set("uDot", h.DotSize);
        frame.Set("uAngle", h.Angle);
        frame.Set("uThreshold", h.Threshold);
        frame.Set("uPaper", h.Paper);
        frame.Set("uStrength", h.Strength);
        frame.Set("uInk", new Vector3(h.InkR, h.InkG, h.InkB));
        frame.Set("uColour", h.Colour ? 1 : 0);
        frame.Set("uFlipY", frame.TopDown ? 0 : 1);
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        MarkFrameDrawn();
    }

    static void PreparePixel(PostPassFrame frame, int palette)
    {
        var l = Bypass ? null : LookValues.Pixel(Effective);
        if (l is null || l.Palette != palette || SkipSdrOnly(frame)) { frame.Skip = true; return; }
        if (!s_paletteArmed[palette])
        {
            s_paletteArmed[palette] = true;
            SafeStart.Arm($"the pixel look '{l.Name}' (palette {LookValues.Palettes[palette]})");
            s_armedAt = FramesDrawn;
        }
        frame.Bind("uBlueNoise", BlueNoise.Texture);
        frame.Set("uPixelSize", l.PixelSize);
        frame.Set("uNativeLines", l.NativeLines);
        frame.Set("uDither", l.Dither);
        frame.Set("uContrast", l.Contrast);
        frame.Set("uShadowLift", l.ShadowLift);
        frame.Set("uHighlightHold", l.HighlightHold);
        frame.Set("uScanlines", l.Scanlines);
        frame.Set("uCrtSoft", l.CrtSoft);
        frame.Set("uBleed", l.Bleed);
        frame.Set("uStrength", l.Strength);
        frame.Set("uLevels", l.Levels);
        frame.Set("uSampling", l.Sampling);
        frame.Set("uLiftNight", l.LiftNight ? 1 : 0);
        frame.Set("uKeepBlack", l.KeepBlack ? 1 : 0);
        frame.Set("uDitherMode", l.DitherMode);
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        frame.Set("uFlipY", frame.TopDown ? 0 : 1);
        MarkFrameDrawn();
    }

    static void PrepareScreen(PostPassFrame frame)
    {
        var c = Bypass ? null : LookValues.Screen(Effective);
        if (c is null || SkipSdrOnly(frame)) { frame.Skip = true; return; }
        frame.Bind("uBlueNoise", BlueNoise.Texture);
        frame.Set("uTime", ScreenPass.Clock(frame.Seconds));
        frame.Set("uFringe", c.Fringe);
        frame.Set("uWobble", c.Wobble);
        frame.Set("uRoll", c.Roll);
        frame.Set("uFlicker", c.Flicker);
        frame.Set("uTracking", c.Tracking);
        frame.Set("uNoise", c.Noise);
        frame.Set("uBleed", c.Bleed);
        frame.Set("uSoften", c.Soften);
        frame.Set("uPhosphor", c.Phosphor);
        frame.Set("uStrength", c.Strength);
        frame.Set("uFlipY", frame.TopDown ? 0 : 1);
        frame.Set("uSplit", Settings.Split ? 1 : 0);
        MarkFrameDrawn();
    }
}

/// <summary>Fisheye lens maths helper.</summary>
public static class FisheyePass
{
    /// <summary>tan of half the vertical field of view, kept to a lens the maths can take (5 to 170 degrees; a broken value = Kenshi's 45).</summary>
    public static float TanHalf(float fovY) => float.IsFinite(fovY) && fovY > 0.087f && fovY < 2.967f ? MathF.Tan(fovY * 0.5f) : MathF.Tan(0.3927f);
}

/// <summary>The focus point PZA's Camera for Meitou publishes every frame (PZA.Camera.Meitou.CameraFocus: Point, Eye, Frame).</summary>
public static class CameraFocusLink
{
    static System.Reflection.FieldInfo? s_point, s_eye, s_frame;
    static bool s_looked;
    static long s_lastFrame = long.MinValue;
    static int s_sameFor;

    public static Vector3? ViewPoint(Matrix4x4 view)
    {
        if (!Find()) return null;
        long frame = (long)s_frame!.GetValue(null)!;
        s_sameFor = frame == s_lastFrame ? s_sameFor + 1 : 0;
        s_lastFrame = frame;
        if (frame == 0 || s_sameFor > 5) return null;
        var point = (Vector3)s_point!.GetValue(null)!;
        var eye = (Vector3)s_eye!.GetValue(null)!;
        return ToView(point - eye, view);
    }

    public static Vector3? ToView(Vector3 rel, Matrix4x4 view)
    {
        var v = Vector3.TransformNormal(rel, view);
        var p = new Vector3(v.X, v.Y, -v.Z);
        return float.IsFinite(p.X + p.Y + p.Z) && p.Z > 0.5f ? p : null;
    }

    static bool Find()
    {
        if (s_looked) return s_point is not null;
        s_looked = true;
        var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PZA.Camera.Meitou.CameraFocus")).FirstOrDefault(x => x is not null);
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
        (s_point, s_eye, s_frame) = (t?.GetField("Point", F), t?.GetField("Eye", F), t?.GetField("Frame", F));
        bool ok = s_point?.FieldType == typeof(Vector3) && s_eye?.FieldType == typeof(Vector3) && s_frame?.FieldType == typeof(long);
        if (!ok) s_point = null;
        Log.Line(ok ? "tilt-shift: PZA's Camera found, the focus follows its character point (Off-centre included)"
            : "tilt-shift: PZA's Camera's focus point not found, the focus is the screen centre");
        return ok;
    }
}

/// <summary>Tilt-Shift camera maths helper (plane normal &amp; flat-ground factor).</summary>
public static class TiltPass
{
    public static float PitchBelowHorizon(Matrix4x4 view) =>
        float.IsFinite(view.M23) ? MathF.Max(0f, MathF.Asin(Math.Clamp(view.M23, -1f, 1f))) : 0f;

    public static (Vector3 N, float Gain) Plane(float pitch, float upright = 1f)
    {
        if (!float.IsFinite(pitch)) pitch = 0f;
        if (!float.IsFinite(upright)) upright = 1f;
        float a = Math.Clamp(upright, 0f, 1f) * pitch;
        var n = new Vector3(0f, MathF.Sin(a), MathF.Cos(a));
        float sp = MathF.Max(MathF.Sin(pitch), 0.05f);
        return (n, Math.Clamp(n.Y + n.Z * MathF.Cos(pitch) / sp, 0.25f, 2f));
    }
}

/// <summary>Noir kept-hue helper.</summary>
public static class NoirPass
{
    public static float KeepHue(int keep) => keep >= 1 && keep < Noirs.KeepHues.Length ? Noirs.KeepHues[keep] : -1f;
}

/// <summary>Screen pass clock helper (wrapped every 1000 s so a float keeps its precision).</summary>
public static class ScreenPass
{
    public static float Clock(double seconds)
    {
        float t = (float)(double.IsFinite(seconds) && seconds > 0 ? seconds % 1000.0 : 0.0);
        return t < 1000f ? t : 0f;
    }
}
