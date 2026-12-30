// PZA's Post-FX for Meitou. Author: PZA. Licence: GPLv3 or later.
// Every user-visible string, English compiled in, other languages from UTF-8 files in the mod folder (localization plan, text rules 1-6):
//   lang\<code>.txt   UTF-8 "key = text", '#' / ';' comments, escapes \n \\ \= \#
// A line whose {1}..{9} placeholder set differs from the English line is refused (English shown); unknown keys are skipped.
// A translation is never a format string: {n} is replaced here. Log lines stay English (they are for us).
// Language: Meitou's own (Loc.Language.Code, "ru_RU" ...), or the Language setting.
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PZA.Looks.Meitou;

public static class Strings
{
    /// <summary>English strings that must be constants (setting attributes). The settings page shows these in English for now.</summary>
    public static class En
    {
        public const string LookLabel = "Retro / Pixel Art";
        public const string LookHint = "Retro console & pixel art looks (Desert 8/16/32, PS1, Soft 240, Game Boy). Off leaves Meitou's picture untouched; Custom unlocks your own slider values below. Menus and text stay sharp.";
        public const string TiltLabel = "Tilt-Shift";
        public const string TiltHint = "A real tilt-shift from depth: the character the camera follows stays sharp from feet to head, nearer and farther things blur like a miniature photo. Miniature = a wide sharp band, HD-2D and Diorama = a narrow one. Picking one fills the Tilt-Shift sliders below.";
        public const string FisheyeLabel = "Fisheye";
        public const string FisheyeHint = "Bends the view like a fisheye lens. Fisheye fills the whole screen; Round shows everything across with black corners, like a real round fisheye. Pairs with PZA's Camera's 0.5x lens.";
        public const string OutlineLabel = "Outline";
        public const string OutlineHint = "Draws lines round characters, buildings and creases from the scene's depth and normals, matching Dust's Outline. PZA Outline = Ultra preset, Ink = thick and dark, Soft = faint, Tilt-Shift = for Tilt-Shift, Stylized = lighter creases, Fine = thin lines, Bold = thick lines. Picking one fills the Outline sliders below.";
        public const string KuwaharaLabel = "Kuwahara";
        public const string KuwaharaHint = "A painted look: smooths areas into strokes while keeping edges sharp (non-linear smoothing). Default = plain strokes; Painted Miniature = the Dust preset; Heavy = big strokes (costs more). Picking one fills the Kuwahara sliders below.";
        public const string KwGroup = "Kuwahara";
        public const string KwRadius = "Brush size";
        public const string KwRadiusHint = "How big the strokes are, in pixels at 1080 lines.";
        public const string KwSharpness = "Edge keeping";
        public const string KwSharpnessHint = "How firmly edges stay sharp (higher = crisper edges, flatter areas).";
        public const string KwStrengthHint = "Mixes the painted picture with Meitou's (1 = fully painted).";
        public const string N64Label = "N64";
        public const string N64Hint = "The Nintendo 64's short draw distance: far things fade into fog in the scene's own colour, and colours get a little stronger. Default = fog you see in ordinary views, sky clear; Soft 240 = the Dust preset. Picking one fills the N64 sliders below.";
        public const string NfGroup = "N64";
        public const string NfFogStart = "Fog start";
        public const string NfFogStartHint = "Where the fog begins (0 = at the camera, 1 = the far horizon).";
        public const string NfFogEnd = "Fog end";
        public const string NfFogEndHint = "Where the fog is full (0 = at the camera, 1 = the far horizon).";
        public const string NfFogAmount = "Fog amount";
        public const string NfFogAmountHint = "How thick the fog is at its end (1 = the fog colour alone).";
        public const string NfFogSky = "Fog the sky";
        public const string NfFogSkyHint = "The sky takes the fog too (the N64 look), or keeps its own colour.";
        public const string NfTintR = "Fog red";
        public const string NfTintG = "Fog green";
        public const string NfTintB = "Fog blue";
        public const string NfTintHint = "Tints the fog (1, 1, 1 = the scene's own average colour).";
        public const string NfSaturation = "Colour strength";
        public const string NfSaturationHint = "Saturation (1 = unchanged).";
        public const string NfStrengthHint = "Mixes the N64 look with Meitou's picture (1 = the full look).";
        public const string ToonLabel = "Toon";
        public const string ToonHint = "Cartoon lighting: the light falls into flat bands with a tinted shadow and rim, live inside Meitou's lighting. Default = plain bands; Kenshi = the Dust preset.";
        public const string ToonCharPop = "Character cel pop";
        public const string ToonCharPopHint = "Uses Meitou's CharacterSurface hook to soften glossy glare and boost character colour pop so characters read cleanly against painted or outlined worlds.";
        public const string TnGroup = "Toon";
        public const string TnStrengthHint = "Mixes the toon light with Meitou's (1 = full toon).";
        public const string TnAutoLight = "Follow the sun";
        public const string TnAutoLightHint = "The bands follow the sun's own strength, so dawn and noon both band well (off: a fixed light reference).";
        public const string TnLightRef = "Light reference";
        public const string TnLightRefHint = "The light that counts as full, when Follow the sun is off.";
        public const string TnShadowEdge = "Shadow edge";
        public const string TnShadowEdgeHint = "Below this share of the full light, a surface is in the shadow band.";
        public const string TnHighEdge = "Highlight edge";
        public const string TnHighEdgeHint = "Above this share of the full light, a surface is in the lit band.";
        public const string TnSoftness = "Band softness";
        public const string TnSoftnessHint = "How soft the steps between bands are (0 = hard cel edges).";
        public const string TnShadowLevel = "Shadow level";
        public const string TnMidLevel = "Mid level";
        public const string TnLitLevel = "Lit level";
        public const string TnLevelHint = "The brightness of that band (the lit level is the full light).";
        public const string TnTintR = "Shadow red";
        public const string TnTintG = "Shadow green";
        public const string TnTintB = "Shadow blue";
        public const string TnTintHint = "The shadow band's tint colour.";
        public const string TnTintAmount = "Shadow tint";
        public const string TnTintAmountHint = "How much the shadow band takes the tint.";
        public const string TnRim = "Rim light";
        public const string TnRimHint = "A light along silhouettes, like a cartoon's rim.";
        public const string TnRimR = "Rim red";
        public const string TnRimG = "Rim green";
        public const string TnRimB = "Rim blue";
        public const string TnRimColourHint = "The rim light's colour.";
        public const string TnSaturation = "Colour strength";
        public const string TnSaturationHint = "Saturation of the surfaces' own colours (1 = unchanged).";
        public const string ComboLabel = "Quick Combos";
        public const string ComboHint = "Multi-effect shortcut: sets several effects at once (same combinations also live in the Quick Panel). Changing any effect afterwards shows Custom here; picking Off turns every effect off.";
        public const string NoirLabel = "Film noir";
        public const string NoirHint = "Hard black and white: deep blacks, a silver tint, darker edges. Sin City keeps one colour (red). Pairs with Meitou's own film grain and vignette (Settings > Graphics).";
        public const string NrGroup = "Film noir";
        public const string NrContrast = "Contrast";
        public const string NrContrastHint = "Black-and-white contrast (1 = as it is).";
        public const string NrCrush = "Black crush";
        public const string NrCrushHint = "How much of the dark end turns pure black.";
        public const string NrTintR = "Tint red";
        public const string NrTintG = "Tint green";
        public const string NrTintB = "Tint blue";
        public const string NrTintHint = "The black and white's tint colour (silver blue, warm print...).";
        public const string NrTintAmount = "Tint amount";
        public const string NrTintAmountHint = "How much of the tint colour shows.";
        public const string NrKeep = "Keep colour";
        public const string NrKeepHint = "One colour that stays in colour (Sin City's red).";
        public const string NrKeepAmount = "Keep amount";
        public const string NrKeepAmountHint = "How strongly the kept colour shows.";
        public const string NrEdge = "Edge darkening";
        public const string NrEdgeHint = "Darker corners, like an old film print.";
        public const string NrStrengthHint = "Mixes the noir with Meitou's picture (1 = full noir).";
        public const string HalftoneLabel = "Halftone";
        public const string HalftoneHint = "Printed dots like a comic book or newspaper. Default = ink dots in the shadows; Newspaper = every tone as dots on paper; Pop Art = cyan, magenta and yellow dots.";
        public const string HtGroup = "Halftone";
        public const string HtDotSize = "Dot size";
        public const string HtDotSizeHint = "Dot spacing in pixels at 1080 lines.";
        public const string HtAngle = "Screen angle";
        public const string HtAngleHint = "The angle of the dot rows, in degrees.";
        public const string HtThreshold = "Shadow start";
        public const string HtThresholdHint = "Where the dots start: low = only the darkest shadows, 1 = every tone.";
        public const string HtPaper = "Paper";
        public const string HtPaperHint = "0 = the picture shows between the dots, 1 = flat paper.";
        public const string HtInkR = "Ink red";
        public const string HtInkG = "Ink green";
        public const string HtInkB = "Ink blue";
        public const string HtInkHint = "The ink colour of single-colour dots.";
        public const string HtColour = "Colour dots";
        public const string HtColourHint = "Cyan, magenta and yellow dots instead of one ink.";
        public const string HtStrengthHint = "Mixes the dots with Meitou's picture (1 = full).";
        public const string ScreenLabel = "Screen";
        public const string ScreenHint = "The screen itself, drawn over everything: Default = an old CRT's wiggle; Chromatic Aberration = red and blue split at the edges (Strong = a little more); VHS and VHS Worn = tape.";
        public const string ScGroup = "Screen";
        public const string ScFringe = "Chromatic aberration";
        public const string ScFringeHint = "Chromatic aberration: red and blue drift apart toward the edges. The presets use 0.002 (Strong 0.003); higher smears.";
        public const string ScWobble = "Wobble";
        public const string ScWobbleHint = "The lines wobble sideways like an old CRT.";
        public const string ScRoll = "Roll";
        public const string ScRollHint = "The picture drifts slowly up and down (vertical hold).";
        public const string ScFlicker = "Flicker";
        public const string ScFlickerHint = "The brightness flickers.";
        public const string ScTracking = "Tracking";
        public const string ScTrackingHint = "A torn band rolls down the picture, like a worn tape.";
        public const string ScNoise = "Noise";
        public const string ScNoiseHint = "Moving snow over the picture.";
        public const string ScBleed = "Colour smear";
        public const string ScBleedHint = "Colour smears sideways while the outlines stay sharp, like tape.";
        public const string ScSoften = "Softness";
        public const string ScSoftenHint = "A softer, blurrier picture.";
        public const string ScPhosphor = "CRT phosphor mask";
        public const string ScPhosphorHint = "RGB phosphor subpixel triads and slot-mask rows like a CRT monitor.";
        public const string ScStrengthHint = "Mixes the screen effect with Meitou's picture (1 = full).";
        public const string SplitLabel = "Compare (left half without)";
        public const string SplitHint = "Shows the left half of the screen without the looks, for a before / after.";
        public const string PresetsLabel = "Quick Panel & Presets";
        public const string PresetsHint = "Opens the live Meitou UI Post-FX Quick Panel (1-click presets, 1-click Quick Save, live Outline sliders, Compare toggle, and PZAFX1 share codes). Also reachable anytime from the FX pill on the HUD.";

        public const string Strength = "Strength";

        public const string PixelGroup = "Pixel look";
        public const string PxSize = "Pixel size";
        public const string PxSizeHint = "Screen pixels per art pixel at 1080 lines (scaled with your screen height). Bigger = chunkier.";
        public const string PxPalette = "Palette";
        public const string PxPaletteHint = "Desert 16 = PZA's 16 desert colours; LEAF 2-bit = 4 shades; Full colour = every hue with fewer levels; PS1 15-bit, N64 16-bit, 8-bit 3-3-2 = those consoles' colour depths; Desert 8 / 32 / Night 16 = PZA's other desert palettes; Game Boy = its four greens.";
        public const string PxLevels = "Levels";
        public const string PxLevelsHint = "Steps per colour channel for the Full colour palette (fewer = more banding).";
        public const string PxDither = "Dither";
        public const string PxDitherHint = "How much the dither pattern mixes neighbouring colours (0 = flat bands).";
        public const string PxDitherMode = "Dither pattern";
        public const string PxDitherModeHint = "Bayer 4x4 = classic crisp grid; Bayer 8x8 = finer ordered ramp; IGN = Interleaved Gradient Noise; Blue Noise = 64x64 Void-and-Cluster organic blue noise.";
        public const string HalationLabel = "35mm Film Halation";
        public const string HalationHint = "Physical 35mm celluloid anti-halation glow in linear HDR (before tone mapping): bright sun, torches and specular highlights scatter a warm crimson-amber halo back into the film emulsion.";
        public const string HlGroup = "35mm Film Halation";
        public const string HlThreshold = "HDR threshold";
        public const string HlThresholdHint = "Linear HDR brightness where halation begins (lower = more glow on highlights; higher = only sun, fire and lamps).";
        public const string HlRadius = "Scatter radius";
        public const string HlRadiusHint = "Width of the film base scatter halo, in 1080p pixels.";
        public const string HlRed = "Emulsion red";
        public const string HlGreen = "Emulsion green";
        public const string HlBlue = "Emulsion blue";
        public const string HlTintHint = "Emulsion backscatter colour (real 35mm film scatters predominantly red-orange).";
        public const string HlStrengthHint = "Intensity of the additive HDR halation scatter.";
        public const string LutLabel = "Color LUT";
        public const string LutHint = "3D colour grading LUT on Meitou's PostTexture API: film stocks, wasteland moods, or your own 256x16 / 1024x32 .png strip LUTs in the mod's luts folder.";
        public const string LtGroup = "Color LUT";
        public const string LtPreset = "LUT table";
        public const string LtPresetHint = "Which 3D LUT table to sample (built-in film/mood LUTs or a custom .png in luts\\).";
        public const string LtTemp = "Temperature";
        public const string LtTempHint = "Warm ochre (+1) to cool slate (-1) colour temperature shift before the LUT.";
        public const string LtSat = "Saturation";
        public const string LtSatHint = "Colour saturation before the LUT (1 = unchanged).";
        public const string LtStrengthHint = "Mixes the graded LUT with Meitou's picture (1 = full grade).";
        public const string KwAnisotropy = "Anisotropy (edge flow)";
        public const string KwAnisotropyHint = "Aligns brush strokes along local edges via a structure tensor (0 = circular disc, 1 = full directional strokes).";
        public const string PxContrast = "Contrast";
        public const string PxContrastHint = "Contrast before the palette (1 = as Meitou draws it).";
        public const string PxShadowLift = "Shadow lift";
        public const string PxShadowLiftHint = "Brightens the darkest parts so night scenes keep detail.";
        public const string PxLiftNight = "Lift only at night";
        public const string PxLiftNightHint = "Fades the shadow lift out in daylight.";
        public const string PxHighlightHold = "Highlight hold";
        public const string PxHighlightHoldHint = "Keeps bright highlights from flattening into the palette's top colour.";
        public const string PxScanlines = "Scanlines";
        public const string PxScanlinesHint = "Dark lines between the rows, like a CRT television.";
        public const string PxCrtSoft = "CRT softness";
        public const string PxCrtSoftHint = "Blurs the pixel edges like a CRT's glow.";
        public const string PxBleed = "Colour smear";
        public const string PxBleedHint = "Smears colour sideways like a composite video cable.";
        public const string PxSampling = "Sampling";
        public const string PxSamplingHint = "Centre = each art pixel takes its centre's colour (crisp); Cell average = the average of its cell (smoother, less shimmer).";
        public const string PxNative = "Native lines";
        public const string PxNativeHint = "Locks the pixel size to an old console's line count (Off = use Pixel size).";
        public const string PxKeepBlack = "Keep pure black";
        public const string PxKeepBlackHint = "Desert 16 keeps true black as an extra colour (outlines and deep shadows stay black).";
        public const string PxStrengthHint = "Mixes the look with Meitou's picture (1 = the full look).";

        public const string TiltGroup = "Tilt-Shift";
        public const string TsWidth = "Sharp band";
        public const string TsWidthHint = "How deep the sharp zone round the character is, in screen heights.";
        public const string TsFalloff = "Falloff";
        public const string TsFalloffHint = "How quickly the blur grows outside the sharp band.";
        public const string TsBlur = "Blur size";
        public const string TsBlurHint = "The biggest blur, in pixels at 1080 lines.";
        public const string TsTop = "Far blur";
        public const string TsTopHint = "Blur on the far side of the sharp band.";
        public const string TsBottom = "Near blur";
        public const string TsBottomHint = "Blur on the near side of the sharp band.";
        public const string TsUpright = "Upright";
        public const string TsUprightHint = "1 = the sharp zone stands straight up (a character is sharp from feet to head, the miniature look); 0 = it faces the camera like a normal lens.";
        public const string TsCentre = "Band centre (no camera point)";
        public const string TsCentreHint = "Where the sharp band sits on screen (0 top, 1 bottom) when PZA's Camera does not give the character's point.";
        public const string TsSaturation = "Saturation";
        public const string TsSaturationHint = "Colour strength (1 = unchanged); miniatures look more saturated.";
        public const string TsContrast = "Contrast";
        public const string TsContrastHint = "Contrast (1 = unchanged).";
        public const string TsStrengthHint = "How much of the blur is used (1 = all of it).";

        public const string FisheyeGroup = "Fisheye";
        public const string FeStrengthHint = "0 = the normal lens, 1 = a full fisheye.";
        public const string FeFit = "Fit";
        public const string FeFitHint = "Fill = the corners stay filled; Full width = round, with black corners.";
        public const string FeEdgeDark = "Edge darkening";
        public const string FeEdgeDarkHint = "Darkens toward the corners like a real fisheye lens.";

        public const string OutlineGroup = "Outline";
        public const string OlDepth = "Depth sensitivity";
        public const string OlDepthHint = "Lines where the depth jumps (outlines round characters and buildings). Smaller = more lines.";
        public const string OlNormal = "Crease sensitivity";
        public const string OlNormalHint = "Lines where surfaces fold (roof edges, wall corners). Smaller = more lines; 0 = no crease lines.";
        public const string OlThickness = "Thickness";
        public const string OlThicknessHint = "Line width in pixels of a 1080p screen, in quarter steps (0.5 = a fine, lighter line; 4 = very bold). With 'Scale with screen' on, the same setting looks the same at 1440p and 4K.";
        public const string OlThin = "Thin detail lines";
        public const string OlThinHint = "How strong lines are on thin things such as grass blades, twigs and wires (1 = as strong as any line, 0 = none). Lower keeps foliage from turning into a black scribble; silhouettes of characters and buildings are not affected.";
        public const string OutlineSmooth = "Smooth lines (anti-aliasing)";
        public const string OutlineSmoothHint = "On: line sides are smoothed at your screen's resolution, so lines drawn from DLSS / FSR / a lower render scale have no stair steps. Off: crisp single-pixel lines (a little cheaper).";
        public const string OutlineScale = "Scale with screen";
        public const string OutlineScaleHint = "On: the line width grows with the screen, so 1 px at 1080p is 2 px at 4K and lines keep their look. Off: the width is in the screen's own pixels (very thin at 4K).";
        public const string OlStrengthHint = "How dark the lines are (1 = the full line colour).";
        public const string OlRed = "Line red";
        public const string OlGreen = "Line green";
        public const string OlBlue = "Line blue";
        public const string OlColourHint = "The line colour (0, 0, 0 = black).";
        public const string OlMaxDepth = "Line distance";
        public const string OlMaxDepthHint = "How far away lines are drawn (0.5 = 2,500 units, 1 = 5,000 units), fading smoothly before the cutoff so distant mountains stay clean.";
        public const string OlDebug = "Debug view";
        public const string OlDebugHint = "Shows raw edge detection instead of the scene: red = depth edges, green = normal/crease edges (matching Dust's Debug View).";

        public const string MeitouLookLabel = "Meitou Grade & Lighting";
        public const string MeitouLookHint = "Temporary overrides of Meitou's own built-in tone map, bloom, vignette, grain and depth of field (never overwrites your saved Meitou settings). Off restores your own settings.";
        public const string LetterboxLabel = "Letterbox";
        public const string LetterboxHint = "Cinema black bars at the chosen picture shape. On Meitou 0.24.1 and newer this drives Meitou's own Letterbox (no second set of bars; Off gives your Meitou Letterbox setting back); on older Meitou PZA draws the bars, last over every other look. Menus and text stay on top.";
        public const string LbGroup = "Letterbox";
        public const string LbAspect = "Aspect ratio";
        public const string LbAspectHint = "Target frame ratio (2.39 = anamorphic cinema, 2.00 = Univisium, 1.85 = widescreen). Wider ratios add taller bars. Meitou's own Letterbox takes 1.33 to 2.76 (wider values are held at 2.76).";
        public const string LbSoftness = "Edge softness";
        public const string LbSoftnessHint = "Feathers the inner edge of the bars (0 = crisp cinema bars). Only on Meitou before 0.24.1, where PZA draws the bars.";
        public const string LbStrengthHint = "Bar opacity (1 = solid black). Only on Meitou before 0.24.1, where PZA draws the bars.";

        public const string LangLabel = "Language";
        public const string LangHint = "auto = the game's language. Needs a restart of the game.";
    }

    /// <summary>The English table: (key, text). Every player-facing runtime string lives here.</summary>
    public static readonly (string Key, string En)[] Table =
    [
        // Debug menu commands
        ("dbg.quickpanel", "PZA's Post-FX: Quick Panel"),
        ("dbg.quickpanel.ok", "Opened PZA's Post-FX Quick Panel."),
        ("dbg.presets", "PZA's Post-FX: Presets"),
        ("dbg.presets.ok", "Opened PZA's Post-FX Presets window."),

        // Quick Panel (Meitou UI HUD pill + floating panel)
        ("qp.title", "PZA'S POST-FX"),
        ("qp.pill.open", "Open PZA's Post-FX Quick Panel (1-click presets, Quick Save, Outline)"),
        ("qp.pill.close", "Close PZA's Post-FX Quick Panel"),
        ("qp.fx.on", "FX: ON"),
        ("qp.fx.off", "FX: OFF"),
        ("qp.fx.tip", "Master Post-FX toggle (keeps your settings)"),
        ("qp.toast.bypass.off", "Post-FX bypassed (OFF)."),
        ("qp.toast.bypass.on", "Post-FX active (ON)."),
        ("qp.split.on", "Split: ON"),
        ("qp.split.off", "Compare"),
        ("qp.split.tip", "Left half vanilla, right half Post-FX"),
        ("qp.toast.split.on", "Compare split ON."),
        ("qp.toast.split.off", "Compare split OFF."),
        ("qp.qsave", "+ Quick Save"),
        ("qp.qsave.tip", "Save current Post-FX settings in 1 click (auto-named Custom 1, 2, ...)"),
        ("qp.share", "Share..."),
        ("qp.share.tip", "Open full Presets Manager for custom names & PZAFX1 share codes"),
        ("qp.outline.hdr", "OUTLINE"),
        ("qp.ol.off", "Off"),
        ("qp.ol.fine", "Fine"),
        ("qp.ol.crisp", "Crisp"),
        ("qp.ol.ink", "Ink"),
        ("qp.ol.custom", "Custom"),
        ("qp.toast.outline", "Outline: {1}"),
        ("qp.ol.thick", "Thickness: {1} px"),
        ("qp.ol.str", "Strength: {1}"),
        ("qp.ol.thick.tip", "Outline width in 1080p pixels"),
        ("qp.ol.str.tip", "Outline opacity"),
        ("qp.lut.off", "LUT: Off"),
        ("qp.lut.on", "LUT: {1}"),
        ("qp.lut.tip", "Click to cycle 3D Color Grading LUTs"),
        ("qp.toast.lut", "Color LUT: {1}"),
        ("qp.hal.off", "Halation: Off"),
        ("qp.hal.on", "Hal: {1}"),
        ("qp.hal.tip", "Click to cycle 35mm HDR Film Halation presets"),
        ("qp.toast.hal", "Halation: {1}"),
        ("qp.saved.hdr", "YOUR SAVED PRESETS ({1})"),
        ("qp.saved.empty", "Click '+ Quick Save' above to save your current look in 1 click."),
        ("qp.load.tip", "Load '{1}'"),
        ("qp.toast.loaded", "Loaded '{1}'."),
        ("qp.btn.save", "Save"),
        ("qp.upd.tip", "Overwrite '{1}' with current settings"),
        ("qp.toast.updated", "Updated '{1}'."),
        ("qp.del.tip", "Delete '{1}'"),
        ("qp.toast.deleted", "Deleted '{1}'."),
        ("qp.rec.hdr", "RECOMMENDED [PZA] PRESETS"),
        ("qp.toast.loaded.rec", "Loaded {1}"),
        ("qp.toast.qsaved", "Quick-saved '{1}'."),

        // Presets Manager window (MyGUI)
        ("win.title", "PZA'S POST-FX PRESETS"),
        ("win.tab.presets", "PRESETS"),
        ("win.tab.help", "HELP"),
        ("win.lbl.name", "Preset name (saves all active Post-FX settings & sliders):"),
        ("win.btn.save", "Save"),
        ("win.lbl.list", "Presets ({1}; [PZA] = recommended, built in) — double-click to load:"),
        ("win.btn.load", "Load"),
        ("win.btn.share", "Share code"),
        ("win.btn.delete", "Delete"),
        ("win.lbl.share", "Share code (PZAFX1:...) — click Share code to export, or paste & Import:"),
        ("win.btn.import", "Import"),
        ("win.status.init", "Type a name and click Save, or pick a saved preset to Load."),
        ("win.status.builtin", "[PZA] names are the built-in presets: save under your own name."),
        ("win.status.saved", "Saved preset '{1}'."),
        ("win.status.pick", "Select a preset first."),
        ("win.status.loaded.rec", "Loaded '{1}': {2}."),
        ("win.status.loaded", "Loaded preset '{1}'."),
        ("win.status.deleted", "Deleted preset '{1}'."),
        ("win.status.exported", "Share code generated for '{1}' ({2} chars) — click the Share box and press Ctrl+C."),
        ("win.status.badshare", "Invalid share code (expected PZAFX1:...)."),
        ("win.status.imported.saved", "Imported and saved preset '{1}'."),
        ("win.status.imported", "Imported preset '{1}'."),
        ("win.help.1.hdr", "SAVING PRESETS"),
        ("win.help.1.body", "Type a name in the top box and click Save. Every Post-FX effect and slider (Outline, Pixel Art, Tilt-Shift, Kuwahara, N64, Toon, Noir, Halftone, Screen, Meitou Look) is saved to mods\\PZAPostFX\\presets\\<name>.json. Saving with an existing name overwrites it."),
        ("win.help.2.hdr", "LOADING & DELETING"),
        ("win.help.2.body", "Click a preset in the list and press Load (or double-click it). All sliders in Settings > Graphics > Post-FX update immediately, including live Toon and Character cel pop."),
        ("win.help.3.hdr", "SHARING ON DISCORD & MEITOU LOOK PRESETS"),
        ("win.help.3.body", "Post-FX settings participate directly in Meitou's native Look Presets and LookBar share codes! You can also click 'Share code' here to copy a compact PZAFX1:... code for Post-FX alone, or paste & Import someone else's code."),
        ("win.help.4.hdr", "RECOMMENDED PRESETS"),
        ("win.help.4.body", "The [PZA] presets at the top ship with the mod: Anime, Hyper Realistic, Cinematic, Painted Miniature, Comic Book, Film Noir, Retro PS1, 16-Bit Miniature, Desert Cinema, Oil Painting and Neon Night. Load one to try it; save under your own name to keep changes."),
        ("win.help.5.hdr", "CONSOLE COMMANDS"),
        ("win.help.5.body", "Open the dev console and run 'postfx' (status), 'postfx preset <name>', 'postfx off', 'postfx on', 'postfx split', or 'postfx share'."),
        ("win.help.6.hdr", "OPENING THIS WINDOW"),
        ("win.help.6.body", "Click 'Open' next to 'Quick Panel & Presets' in Settings > Graphics > Post-FX, or open it from F10 > Mods. Esc closes it; F7 hides it with the HUD."),

        // Preset store / shared errors
        ("err.nofolder", "Mod folder not set."),
        ("err.save.failed", "Save failed: {1}"),
        ("err.load.failed", "Load failed: {1}"),
        ("err.delete.failed", "Delete failed: {1}"),
        ("err.preset.badname", "Enter a valid preset name."),
        ("err.preset.notfound", "Preset file not found."),
        ("err.preset.unreadable", "Preset file is unreadable."),
        ("err.preset.del.notfound", "Preset not found."),

        // Recommended preset blurbs (preset names stay English)
        ("rec.anime", "cel lighting, character pop, ink lines, soft painted shading"),
        ("rec.realistic", "no stylising: Meitou's own photographic chain and a faint chromatic aberration"),
        ("rec.cinematic", "2.39:1 bars, shallow focus, film grain"),
        ("rec.painted", "a painted tabletop diorama"),
        ("rec.comic", "cel lighting, character pop, ink lines, halftone dots"),
        ("rec.noir", "black and white on an old print"),
        ("rec.ps1", "the PlayStation on a CRT with phosphor triads"),
        ("rec.16bit", "chunky desert pixel art, tilt-shift"),
        ("rec.desert", "Kodak Desert 3D LUT, 35mm film halation, 2.39:1 bars, subtle lens fringe"),
        ("rec.oil", "anisotropic edge-flowing brushwork, soft outlines, warm desert grade"),
        ("rec.neon", "CineStill 800T 35mm halation, Cyberpunk Neon LUT, moody night grading"),

        // Dev console commands (`postfx`)
        ("con.help", "Control PZA's Post-FX live: status, master bypass (on/off), compare split, load preset, export share code, or open Presets window."),
        ("con.off", "PZA Post-FX bypassed (OFF). Run 'postfx on' to restore."),
        ("con.on", "PZA Post-FX active (ON)."),
        ("con.split", "Compare split {1}."),
        ("con.presets", "Opened PZA's Post-FX Presets window."),
        ("con.preset.usage", "Usage: postfx preset <name>  (e.g. 'postfx preset Anime' or a saved preset name)"),
        ("con.preset.rec", "Loaded recommended preset '{1}'."),
        ("con.preset.loaded", "Loaded preset '{1}'."),
        ("con.preset.missing", "Preset '{1}' not found. Built-in presets: {2}"),
        ("con.luts.custom", "Built-in LUTs: {1} | Custom (.png in luts\\): {2}"),
        ("con.luts.none", "Built-in LUTs: {1} | No custom .png LUTs found in luts\\"),
        ("con.lut.usage", "Usage: postfx lut <name|off>  (built-in LUT name, short name, or custom .png stem in luts\\)"),
        ("con.lut.off", "Color LUT OFF."),
        ("con.lut.set", "Color LUT set to '{1}'."),
        ("con.lut.custom", "Loaded custom PNG LUT '{1}'."),
        ("con.lut.missing", "LUT '{1}' not found. Run 'postfx luts' to list available LUTs."),
        ("con.set.usage", "Usage: postfx set <Key> <Value>"),
        ("con.set.unknown", "Unknown setting '{1}'."),
        ("con.set.badval", "Cannot parse '{1}' for {2} ({3})."),
        ("con.set.ok", "Set {1} = {2}."),
        ("con.unknown", "Unknown subcommand '{1}'. {2}"),
        ("con.status", "PZA Post-FX {1} [{2}] Split={3} Passes={4}: {5}"),
        ("con.state.on", "ON"),
        ("con.state.off", "OFF"),
        ("con.state.bypassed", "BYPASSED"),
        ("con.none", "none"),
    ];

    static readonly Dictionary<string, string> s_en = Table.ToDictionary(t => t.Key, t => t.En, StringComparer.Ordinal);
    static readonly Dictionary<string, string> s_text = new(StringComparer.Ordinal);

    /// <summary>The language in use: "en", "ru", "zh" or "ja".</summary>
    public static string Lang { get; private set; } = "en";

    /// <summary>"ru_RU" / "ru" / "RU" -> "ru"; anything else (de, fr, ...) -> null.</summary>
    public static string? CodeFor(string? v)
    {
        if (string.IsNullOrEmpty(v) || v.Length < 2) return null;
        string c = v[..2].ToLowerInvariant();
        return c is "en" or "ru" or "zh" or "ja" ? c : null;
    }

    /// <summary>Picks the language and loads its file; returns the log lines (English).</summary>
    public static List<string> Init(string modFolder, string gameLanguage, string setting)
    {
        var log = new List<string>();
        s_text.Clear();
        string code = CodeFor(gameLanguage) ?? "en";
        if (!string.Equals(setting, "auto", StringComparison.OrdinalIgnoreCase))
            code = CodeFor(setting) ?? code;
        Lang = code;
        log.Add($"language: Meitou runs in '{gameLanguage}', setting '{setting}' -> {code}");
        if (code == "en") return log;

        string file = Path.Combine(modFolder, "lang", code + ".txt");
        if (!File.Exists(file))
        {
            log.Add($"language: {Path.GetFileName(file)} not found - English for its keys");
        }
        else
        {
            var (ok, refused) = Load(File.ReadAllBytes(file), s_text);
            log.Add($"language: {Path.GetFileName(file)}: {ok} texts used, {refused.Count} line(s) refused"
                + (refused.Count > 0 ? ": " + string.Join(", ", refused.Take(10)) : ""));
        }
        var missing = Table.Where(t => !s_text.ContainsKey(t.Key)).Select(t => t.Key).ToList();
        if (missing.Count > 0) log.Add("language: shown in English: " + string.Join(", ", missing));
        return log;
    }

    static readonly Regex Placeholder = new(@"\{([1-9])\}", RegexOptions.CultureInvariant);
    static string PlaceholderSet(string s) => string.Concat(Placeholder.Matches(s).Select(m => m.Groups[1].Value).Distinct().OrderBy(x => x));

    /// <summary>Parses one language file into <paramref name="into"/> (only keys this build knows). Returns the count used and the refused
    /// lines ("line N reason"). Public for the offline check.</summary>
    public static (int Used, List<string> Refused) Load(byte[] data, Dictionary<string, string> into)
    {
        var refused = new List<string>();
        int used = 0;
        string text;
        try { text = new UTF8Encoding(false, true).GetString(data); }
        catch (DecoderFallbackException) { refused.Add("file: not valid UTF-8"); return (0, refused); }
        if (text.Length > 0 && text[0] == '\uFEFF') text = text[1..];
        string[] lines = text.Split('\n');
        for (int n = 0; n < lines.Length; n++)
        {
            string line = lines[n].TrimEnd('\r').Trim(' ', '\t');
            if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
            int eq = line.IndexOf('=');
            if (eq <= 0) { refused.Add($"line {n + 1} no key"); continue; }
            string key = line[..eq].TrimEnd(' ', '\t');
            if (!s_en.TryGetValue(key, out var english)) continue;
            string raw = line[(eq + 1)..].TrimStart(' ', '\t');
            var sb = new StringBuilder();
            bool bad = raw.Length == 0;
            for (int i = 0; i < raw.Length && !bad; i++)
            {
                char c = raw[i];
                if (c == '\t' || c < 0x20) { bad = true; break; }
                if (c != '\\') { sb.Append(c); continue; }
                if (i + 1 >= raw.Length) { bad = true; break; }
                char d = raw[++i];
                if (d == 'n') sb.Append('\n'); else if (d is '\\' or '=' or '#') sb.Append(d); else bad = true;
            }
            if (bad) { refused.Add($"line {n + 1} {key} (bad text or escape)"); continue; }
            string val = sb.ToString();
            if (PlaceholderSet(val) != PlaceholderSet(english)) { refused.Add($"line {n + 1} {key} (placeholders differ from English)"); continue; }
            if (into.ContainsKey(key)) { refused.Add($"line {n + 1} {key} (duplicate, first kept)"); continue; }
            into[key] = val; used++;
        }
        return (used, refused);
    }

    /// <summary>The text for a key in the language in use (English when missing; the key itself when unknown, so a gap shows).</summary>
    public static string T(string key) => s_text.TryGetValue(key, out var s) ? s : s_en.TryGetValue(key, out var e) ? e : key;

    /// <summary>T(key) with {1}..{9} replaced (never a format string).</summary>
    public static string TF(string key, params string[] args)
    {
        string s = T(key);
        for (int i = 0; i < args.Length && i < 9; i++) s = s.Replace("{" + (i + 1).ToString(CultureInfo.InvariantCulture) + "}", args[i]);
        return s;
    }
}
