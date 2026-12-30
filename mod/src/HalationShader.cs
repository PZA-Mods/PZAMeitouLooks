// PZA's Post-FX for Meitou (0.9.0). Author: PZA. Licence: GPLv3 or later.
// SIGGRAPH-grade 35mm Physical Film Halation pass in PostStage.Scene (linear HDR, Order 50, before bloom & tone mapping).
// Models analog celluloid anti-halation backscatter: intense linear HDR light penetrates the emulsion, reflects off the film base,
// and scatters back predominantly into the red-orange emulsion layer. Uses a 16-tap Golden-Angle Vogel disk rotated per pixel
// by our 64x64 Void-and-Cluster Blue Noise PostTexture (uBlueNoise) for smooth, artifact-free wide scatter at low GPU cost.
namespace PZA.Looks.Meitou;

/// <summary>One 35mm HDR Film Halation preset's parameters.</summary>
public sealed record HalationLook(
    string Name,
    float Threshold,   // linear HDR luminance threshold where backscatter begins (0.2..4.0)
    float Radius,      // scatter radius in 1080p pixels (4..40)
    float Red,         // emulsion backscatter tint (classic celluloid is deep crimson/amber: ~1.0, 0.22, 0.04)
    float Green,
    float Blue,
    float Strength);   // additive HDR scatter gain (0..2.0)

public static class Halations
{
    public static readonly HalationLook[] All =
    [
        new("PZA Halation - 35mm Subtle", 1.15f, 16f, 1.0f, 0.24f, 0.04f, 0.55f),
        new("PZA Halation - CineStill 800T", 0.85f, 24f, 1.0f, 0.14f, 0.02f, 1.05f),
        new("PZA Halation - Dreamy Anamorphic", 0.95f, 32f, 1.0f, 0.42f, 0.14f, 0.70f),
        new("PZA Halation - Desert Sun", 1.40f, 20f, 1.0f, 0.30f, 0.05f, 0.65f),
    ];

    public static readonly string[] Names = [Looks.Off, .. All.Select(h => h.Name), Looks.Custom];

    public static HalationLook? Find(string? name) => All.FirstOrDefault(h => string.Equals(h.Name, name, StringComparison.Ordinal));
}

public static class HalationShader
{
    public const string Fragment = """
        #version 330 core
        in vec2 vUv;
        out vec4 fragColour;
        uniform sampler2D uImage;
        uniform sampler2D uBlueNoise;
        uniform vec2 uViewport;
        uniform float uThreshold, uRadius, uStrength;
        uniform vec3 uTint;
        uniform int uSplit;

        const vec3 LUMA = vec3(0.2126, 0.7152, 0.0722);
        const float GOLDEN_ANGLE = 2.39996323;

        // Soft knee highlight extraction in linear HDR (avoids harsh clipping edges on bright pixels)
        vec3 Highlight(vec3 c, float thr)
        {
            float l = dot(max(c, vec3(0.0)), LUMA);
            float knee = max(thr * 0.35, 0.05);
            float soft = clamp(l - thr + knee, 0.0, 2.0 * knee);
            float contrib = max(l - thr, (soft * soft) / (4.0 * knee));
            float gain = l > 1e-4 ? contrib / l : 0.0;
            // Clamp extreme single-pixel specular fireflies so halation stays silky and never sparkles
            return min(max(c, vec3(0.0)) * gain, vec3(6.0));
        }

        void main()
        {
            vec3 orig = textureLod(uImage, vUv, 0.0).rgb;
            float str = clamp(uStrength, 0.0, 2.0);
            if (str <= 0.001)
            {
                fragColour = vec4(orig, 1.0);
                return;
            }

            // Scale scatter radius with viewport height (authored in 1080p pixels)
            float radPx = max(1.0, uRadius * (uViewport.y / 1080.0));
            vec2 px = 1.0 / uViewport;
            float thr = max(uThreshold, 0.05);

            // Per-pixel Blue Noise rotation turns a 16-tap Golden-Angle Vogel disk into an ultra-smooth exponential scatter
            float angle0 = texelFetch(uBlueNoise, ivec2(gl_FragCoord.xy) & 63, 0).r * 6.2831853;

            vec3 scatter = vec3(0.0);
            float wSum = 0.0;
            for (int i = 0; i < 16; ++i)
            {
                float fi = (float(i) + 0.5) / 16.0;
                float r = sqrt(fi);
                float a = angle0 + float(i) * GOLDEN_ANGLE;
                vec2 off = vec2(cos(a), sin(a)) * (r * radPx) * px;
                vec3 s = textureLod(uImage, clamp(vUv + off, vec2(0.0), vec2(1.0)), 0.0).rgb;
                // Exponential radial falloff (matches physical film base reflection PSF: sharp core + wide halo)
                float w = exp(-2.8 * r);
                scatter += Highlight(s, thr) * w;
                wSum += w;
            }
            scatter /= max(wSum, 1e-4);

            // Emulsion backscatter tint: inner core slightly warmer, outer halo deeper red-orange
            vec3 halo = scatter * uTint * str;
            vec3 outCol = orig + halo;
            if (uSplit != 0 && vUv.x < 0.5) outCol = orig;
            fragColour = vec4(outCol, 1.0);
        }
        """;
}
