// PZA's Post-FX for Meitou (0.9.0). Author: PZA. Licence: GPLv3 or later.
// 3D Color Grading LUT pass on Meitou's PostTexture API (PostStage.Picture, Order 250).
// Supports 256x16 (16^3) built-in & custom LUTs and 1024x32 (32^3) custom .png strip LUTs,
// with exact half-texel-corrected trilinear interpolation, Oklab-inspired temperature/saturation,
// and spatiotemporal Void-and-Cluster Blue Noise anti-banding (Wolfe et al. 2022 golden-ratio shift).
namespace PZA.Looks.Meitou;

public static class LutShader
{
    public const string Fragment = """
        #version 330 core
        in vec2 vUv;
        out vec4 fragColour;
        uniform sampler2D uImage;
        uniform sampler2D uLut;
        uniform sampler2D uBlueNoise;
        uniform float uLutSize;
        uniform float uTemp;
        uniform float uSat;
        uniform float uStrength;
        uniform float uTime;
        uniform int uSplit;

        vec3 SampleLut(vec3 c)
        {
            float N = max(uLutSize, 2.0);
            vec3 sc = clamp(c, 0.0, 1.0) * (N - 1.0);
            float z0 = floor(sc.b);
            float z1 = min(z0 + 1.0, N - 1.0);
            float fz = sc.b - z0;
            float u0 = (z0 * N + sc.r + 0.5) / (N * N);
            float u1 = (z1 * N + sc.r + 0.5) / (N * N);
            float v  = (sc.g + 0.5) / N;
            vec3 c0 = texture(uLut, vec2(u0, v)).rgb;
            vec3 c1 = texture(uLut, vec2(u1, v)).rgb;
            return mix(c0, c1, fz);
        }

        void main()
        {
            vec3 orig = texture(uImage, vUv).rgb;
            vec3 c = clamp(orig, 0.0, 1.0);

            // Temperature shift (warm ochre <-> cool slate) and perceptual luma saturation before LUT
            float temp = clamp(uTemp, -1.0, 1.0);
            if (abs(temp) > 0.001)
            {
                vec3 warm = vec3(1.0 + 0.14 * temp, 1.0 + 0.03 * temp, 1.0 - 0.14 * temp);
                c = clamp(c * warm, 0.0, 1.0);
            }
            float luma = dot(c, vec3(0.2126, 0.7152, 0.0722));
            c = clamp(mix(vec3(luma), c, max(uSat, 0.0)), 0.0, 1.0);

            // Trilinear 3D strip LUT lookup
            vec3 graded = SampleLut(c);

            // Spatiotemporal Blue Noise dither (+-0.5/255) eliminates 8-bit SDR banding in smooth skies/gradients
            float bn = texelFetch(uBlueNoise, ivec2(gl_FragCoord.xy) & 63, 0).r;
            float stbn = fract(bn + fract(uTime * 37.0) * 0.61803398875);
            graded = clamp(graded + (stbn - 0.5) / 255.0, 0.0, 1.0);

            vec3 outCol = mix(orig, graded, clamp(uStrength, 0.0, 1.0));
            if (uSplit != 0 && vUv.x < 0.5) outCol = orig;
            fragColour = vec4(outCol, 1.0);
        }
        """;
}
