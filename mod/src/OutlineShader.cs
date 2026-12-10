// PZA's Post-FX for Meitou. Author: PZA. Licence: GPLv3 or later.
// 0.4.0 / 0.7.0: PZA Outline, our own edge pass with full Dust Rendering Framework parity (the Dust Outline settings were the guide; all maths
// is written fresh in GLSL 330):
// - DEPTH lines (silhouettes): point-sampled texelFetch Laplacian of INVERSE view depth (1/z) over the four neighbours, divided by the centre's
//   1/z. 1/z is linear on any flat surface, so a grazing floor gives 0; a silhouette jump gives a strong line; point sampling avoids bilinear
//   depth smearing under upscalers (FSR/DLSS/TAA).
// - CREASE / NORMAL lines (folds): Roberts Cross sum of both diagonal normal differences across a Thickness-sized quad. When Meitou's packed
//   surface target (_giAlbedo, GI/SSR) is populated, reads the real octahedral world-space shading normals directly (zero silhouette halo, zero
//   far-terrain noise). Otherwise (or on pixels without a surface normal, e.g. foliage/water), falls back to minimum-depth-delta view-space
//   normals with depth-jump rejection so silhouettes never tilt the normal or create thick ghost creases.
// - DISTANCE CUTOFF & FADE: MaxDepth scales a fixed 5,000-unit reference distance (capped to the view's far plane), so Ultra's 0.5 = 2,500 units
//   (active play area and town, never distant mountains 30,000+ units away on Meitou's 60,000+ far plane), with a smooth fade over the outer 35%.
// - DEBUG VIEW: Red = depth edges, Green = normal/crease edges (matching Dust's DebugView).
namespace PZA.Looks.Meitou;

public static class OutlineShader
{
    /// <summary>Reference distance (world units) for MaxDepth = 1.0: 5,000 units (~500 m), so Ultra's 0.5 = 2,500 units (whole town &amp; mid-ground,
    /// without outlining distant mountains on Meitou's 60,000+ view distance).</summary>
    public const float ReferenceFar = 5000f;
    /// <summary>0.7.6: how much the local depth slope (share of the inverse depth) raises the depth line's threshold: ground seen nearly
    /// edge-on bends far less than it slopes, a real edge bends as much as it jumps. The shader's GRAZE.</summary>
    public const double Graze = 0.5;

    public static string Fragment(string depthConvention, bool useSurface = false) =>
        "#version 330 core\n" + depthConvention + Head + (useSurface ? SurfaceHelper : DepthOnlyHelper) + Tail;

    const string Head = """
        in vec2 vUv;
        out vec4 fragColour;
        uniform sampler2D uImage;     // the picture so far (LDR, display size)
        uniform sampler2D uDepth;     // the scene depth (render size)
        uniform vec2 uPlanes;
        uniform float uDepthThr, uNormalThr, uThickness, uStrength, uMaxDepth, uRefFar, uTanHalfFov, uAspect, uScaleRes, uSmooth, uThin;
        uniform vec3 uColour;
        uniform int uFlipY, uSplit, uDebug;
        const float GRAZE = 0.5;   // OutlineShader.Graze: how much the local depth slope raises the line threshold (0.7.6)

        float ViewZAt(ivec2 px, ivec2 size)
        {
            float d = texelFetch(uDepth, clamp(px, ivec2(0), size - 1), 0).r;
            return depthIsSky(d) ? 0.0 : depthViewZ(d, uPlanes);
        }
        float InvZ(float z) { return z > 0.0 ? 1.0 / max(z, 1e-3) : 0.0; }   // fuzz 2026-11-19: a near-zero depth overflowed 1/z (NaN lines)
        vec3 ViewPosAt(ivec2 px, ivec2 size, float z)
        {
            vec2 uv = (vec2(px) + 0.5) / vec2(size);
            float picY = uFlipY != 0 ? 1.0 - uv.y : uv.y;
            return vec3((uv.x * 2.0 - 1.0) * uAspect * uTanHalfFov, (1.0 - picY * 2.0) * uTanHalfFov, 1.0) * z;
        }

        // Unit-safe normal difference (1 - dot(na, nb), exact 0 for identical inputs, 0 for degenerate/zero normals).
        float NormalDiff(vec3 a, vec3 b)
        {
            float aa = dot(a, a), bb = dot(b, b);
            if (aa <= 1e-4 || bb <= 1e-4) return 0.0;
            vec3 d = a * inversesqrt(aa) - b * inversesqrt(bb);
            return 0.5 * dot(d, d);
        }

        // Silhouette-safe view-space normal from depth: picks the nearer neighbour on each axis so edges do not tilt the normal.
        vec3 DepthNormalAt(ivec2 p, ivec2 size, float z)
        {
            if (z <= 0.0) return vec3(0.0);
            float wC = InvZ(z);
            float zL = ViewZAt(p - ivec2(1, 0), size), zR = ViewZAt(p + ivec2(1, 0), size);
            float zU = ViewZAt(p - ivec2(0, 1), size), zD = ViewZAt(p + ivec2(0, 1), size);
            float dL = zL > 0.0 ? abs(InvZ(zL) - wC) : 1e30;
            float dR = zR > 0.0 ? abs(InvZ(zR) - wC) : 1e30;
            float dU = zU > 0.0 ? abs(InvZ(zU) - wC) : 1e30;
            float dD = zD > 0.0 ? abs(InvZ(zD) - wC) : 1e30;
            if (min(dL, dR) > 0.1 * wC || min(dU, dD) > 0.1 * wC) return vec3(0.0);
            vec3 pC = ViewPosAt(p, size, z);
            vec3 dx = dR < dL ? ViewPosAt(p + ivec2(1, 0), size, zR) - pC : pC - ViewPosAt(p - ivec2(1, 0), size, zL);
            vec3 dy = dD < dU ? ViewPosAt(p + ivec2(0, 1), size, zD) - pC : pC - ViewPosAt(p - ivec2(0, 1), size, zU);
            vec3 n = cross(dx, dy);
            float nn = dot(n, n);
            if (nn <= 1e-12) return vec3(0.0);
            n *= inversesqrt(nn);
            return dot(n, -pC) < 0.0 ? -n : n;
        }
        """;

    const string SurfaceHelper = """
        uniform usampler2D uSurface;  // Meitou's _giAlbedo (octahedral world-space shading normals when bit 8 of w is set)

        vec3 OctDecode(vec2 p)
        {
            vec3 d = vec3(p.x, 1.0 - abs(p.x) - abs(p.y), p.y);
            if (d.y < 0.0) d.xz = (1.0 - abs(d.zx)) * vec2(d.x >= 0.0 ? 1.0 : -1.0, d.z >= 0.0 ? 1.0 : -1.0);
            return normalize(d);
        }

        bool SurfaceNormalAt(ivec2 p, ivec2 size, out vec3 n)
        {
            uvec4 s = texelFetch(uSurface, clamp(p, ivec2(0), size - 1), 0);
            if ((s.w & 256u) == 0u) { n = vec3(0.0); return false; }
            n = OctDecode(vec2(s.xy) / 65535.0 * 2.0 - 1.0);
            return true;
        }

        float NormalEdge(ivec2 c, ivec2 size, int t, float zC, float zR, float zD)
        {
            // Fade crease/normal lines out with distance so close-up characters and buildings keep crisp internal creases
            // without turning distant cliffs, rocks and foliage into noisy flicker (silhouettes remain via depthE).
            float creaseFade = 1.0 - smoothstep(180.0, 800.0, zC);
            if (creaseFade <= 0.0) return 0.0;
            ivec2 pR = c + ivec2(t, 0), pD = c + ivec2(0, t), pRD = c + ivec2(t, t);
            vec3 n00, n10, n01, n11;
            if (SurfaceNormalAt(c, size, n00) && SurfaceNormalAt(pR, size, n10)
                && SurfaceNormalAt(pD, size, n01) && SurfaceNormalAt(pRD, size, n11))
            {
                float fold = NormalDiff(n00, n11) + NormalDiff(n10, n01);
                return smoothstep(uNormalThr, 1.5 * uNormalThr + 1e-5, fold) * creaseFade;
            }
            float nearFallback = 1.0 - smoothstep(180.0, 500.0, zC);
            if (nearFallback <= 0.0) return 0.0;
            float zRD = ViewZAt(pRD, size);
            if (min(min(zR, zD), zRD) <= 0.0) return 0.0;
            n00 = DepthNormalAt(c, size, zC);
            n10 = DepthNormalAt(pR, size, zR);
            n01 = DepthNormalAt(pD, size, zD);
            n11 = DepthNormalAt(pRD, size, zRD);
            float fold = NormalDiff(n00, n11) + NormalDiff(n10, n01);
            return smoothstep(uNormalThr, 1.5 * uNormalThr + 1e-5, fold) * nearFallback;
        }
        """;

    const string DepthOnlyHelper = """
        float NormalEdge(ivec2 c, ivec2 size, int t, float zC, float zR, float zD)
        {
            float creaseFade = 1.0 - smoothstep(180.0, 650.0, zC);
            if (creaseFade <= 0.0) return 0.0;
            ivec2 pR = c + ivec2(t, 0), pD = c + ivec2(0, t), pRD = c + ivec2(t, t);
            float zRD = ViewZAt(pRD, size);
            if (min(min(zR, zD), zRD) <= 0.0) return 0.0;
            vec3 n00 = DepthNormalAt(c, size, zC);
            vec3 n10 = DepthNormalAt(pR, size, zR);
            vec3 n01 = DepthNormalAt(pD, size, zD);
            vec3 n11 = DepthNormalAt(pRD, size, zRD);
            float fold = NormalDiff(n00, n11) + NormalDiff(n10, n01);
            return smoothstep(uNormalThr, 1.5 * uNormalThr + 1e-5, fold) * creaseFade;
        }
        """;

    const string Tail = """
        // 0.7.6: a tap w that lands in a hairline crack (farther than us, and the pixel past it, wPast, agrees with us far more closely than
        // the hole is deep) reads as the surface: on the straight line from us to the pixel past it (t of t + 1 of the way: a slope stays flat).
        float CrackFill(float wC, float w, ivec2 past, ivec2 size, float thr, int t)
        {
            if (w >= wC - thr * wC) return w;
            float wPast = InvZ(ViewZAt(past, size));
            return (wPast - w > thr * wC && abs(wPast - wC) < 0.25 * (wC - w)) ? wC + (wPast - wC) * float(t) / float(t + 1) : w;
        }

        // Returns vec2(depthEdge, normalEdge) of depth pixel c at a tap distance of t depth pixels, stabilised against distant sub-pixel
        // foliage jitter and faded toward the far cut. 0.7.6: thin things (a grass blade, a twig: the centre nearer or farther than BOTH
        // neighbours on an axis) draw at uThin of the strength, so foliage stops turning into a black scribble while silhouettes stay.
        vec2 EdgesAt(int t, ivec2 c, ivec2 size, float maxDist)
        {
            float zC = ViewZAt(c, size);
            if (zC <= 0.0 || zC >= maxDist) return vec2(0.0);
            float zL = ViewZAt(c - ivec2(t, 0), size), zR = ViewZAt(c + ivec2(t, 0), size);
            float zU = ViewZAt(c - ivec2(0, t), size), zD = ViewZAt(c + ivec2(0, t), size);
            float wC = InvZ(zC);   // > 0: zC > 0 here
            float wL = InvZ(zL), wR = InvZ(zR), wU = InvZ(zU), wD = InvZ(zD);
            float distFrac = clamp(zC / max(maxDist, 1.0), 0.0, 1.0);
            float effDepthThr = uDepthThr * (1.0 + 3.0 * distFrac * distFrac);
            // 0.7.6: a hairline crack (a 1-pixel gap between two terrain tiles or meshes of one surface, the far background showing
            // through): the centre farther than both sides while the sides agree far more closely than the hole is deep. No line on it,
            // and a tap that lands in one reads the pixel past it (the user's 2026-11-28 shot: straight vertical streaks down the ground).
            if ((wC < min(wL, wR) - effDepthThr * wC && abs(wL - wR) < 0.25 * (min(wL, wR) - wC))
                || (wC < min(wU, wD) - effDepthThr * wC && abs(wU - wD) < 0.25 * (min(wU, wD) - wC)))
                return vec2(0.0);
            wL = CrackFill(wC, wL, c - ivec2(t + 1, 0), size, effDepthThr, t);
            wR = CrackFill(wC, wR, c + ivec2(t + 1, 0), size, effDepthThr, t);
            wU = CrackFill(wC, wU, c - ivec2(0, t + 1), size, effDepthThr, t);
            wD = CrackFill(wC, wD, c + ivec2(0, t + 1), size, effDepthThr, t);
            float lap = abs(wL + wR + wU + wD - 4.0 * wC) / wC;
            // 0.7.6: ground seen nearly edge-on. Its depth slopes steeply, so a small bump bends it past the threshold and drew short dashes
            // across flat ground (headless 0.24.1, 2026-11-28). A real edge is a jump (the bend as big as the slope); smooth ground bends far
            // less than it slopes. The threshold rises with the local slope, so dashes go and silhouettes stay.
            float slope = 0.5 * max(abs(wR - wL), abs(wD - wU)) / wC;
            float graze = effDepthThr + GRAZE * slope;
            float depthE = smoothstep(graze, 1.5 * graze, lap);
            float jump = effDepthThr * wC;
            // Suppress isolated 1-pixel depth spikes at distance (alpha-tested foliage/grass cards flickering under TAA/FSR/DLSS jitter).
            if (abs(wL - wC) > jump && abs(wR - wC) > jump && abs(wU - wC) > jump && abs(wD - wC) > jump)
                depthE *= 1.0 - smoothstep(180.0, 550.0, zC);
            float normalE = uNormalThr > 0.0 ? NormalEdge(c, size, t, zC, zR, zD) : 0.0;
            bool thinX = (wL - wC) * (wR - wC) > 0.0 && min(abs(wL - wC), abs(wR - wC)) > jump;
            bool thinY = (wU - wC) * (wD - wC) > 0.0 && min(abs(wU - wC), abs(wD - wC)) > jump;
            float thin = (thinX || thinY) ? clamp(uThin, 0.0, 1.0) : 1.0;
            float fade = 1.0 - smoothstep(maxDist * 0.55, maxDist, zC);
            return vec2(depthE, normalE) * (thin * fade);
        }

        // One depth pixel's edge at the line width w: whole taps t0 and t0 + 1 blended by the fraction (0.7.6, OutlineMath.Blend).
        vec2 EdgesW(ivec2 c, ivec2 size, float maxDist, int t0, float f)
        {
            vec2 e = EdgesAt(t0, c, size, maxDist);
            if (f > 0.001) e = mix(e, EdgesAt(t0 + 1, c, size, maxDist), f);
            return e;
        }

        // 0.7.6: the line width in 1080p pixels, scaled to the depth's height when uScaleRes is on (as thick at 4K as at 1080p); under one
        // pixel the coverage fades with the width. Smooth lines (uSmooth): the screen pixel's edge is the four nearest depth pixels' edges
        // weighted by where it falls between them (bilinear), so a line drawn from a smaller depth image (DLSS / FSR / a render scale) has
        // soft, anti-aliased sides instead of stair steps. Then the haze: distant lines fade where dust washes out the picture's contrast.
        vec2 Edges(vec3 imgC)
        {
            ivec2 size = textureSize(uDepth, 0);
            float maxDist = min(uMaxDepth * uRefFar, uPlanes.y * 0.99);
            float w = uThickness * (uScaleRes != 0.0 ? float(size.y) / 1080.0 : 1.0);
            w = uThickness > 0.0 ? clamp(w, 0.25, 8.0) : 1.0;   // a NaN or <= 0 setting: 1 px; a huge one: 8
            int t0 = max(1, int(floor(w)));
            float f = w >= 1.0 ? clamp(w - float(t0), 0.0, 1.0) : 0.0;
            ivec2 nearest = clamp(ivec2(floor(vUv * vec2(size))), ivec2(0), size - 1);
            vec2 e;
            if (uSmooth != 0.0)
            {
                vec2 p = vUv * vec2(size) - 0.5;
                ivec2 c0 = ivec2(floor(p));
                vec2 fr = clamp(p - floor(p), 0.0, 1.0);
                vec4 wt = vec4((1.0 - fr.x) * (1.0 - fr.y), fr.x * (1.0 - fr.y), (1.0 - fr.x) * fr.y, fr.x * fr.y);
                e = vec2(0.0);
                float used = (wt.x > 0.002 ? wt.x : 0.0) + (wt.y > 0.002 ? wt.y : 0.0) + (wt.z > 0.002 ? wt.z : 0.0) + (wt.w > 0.002 ? wt.w : 0.0);
                if (wt.x > 0.002) e += wt.x * EdgesW(clamp(c0, ivec2(0), size - 1), size, maxDist, t0, f);
                if (wt.y > 0.002) e += wt.y * EdgesW(clamp(c0 + ivec2(1, 0), ivec2(0), size - 1), size, maxDist, t0, f);
                if (wt.z > 0.002) e += wt.z * EdgesW(clamp(c0 + ivec2(0, 1), ivec2(0), size - 1), size, maxDist, t0, f);
                if (wt.w > 0.002) e += wt.w * EdgesW(clamp(c0 + ivec2(1, 1), ivec2(0), size - 1), size, maxDist, t0, f);
                e /= max(used, 1e-6);   // the skipped tiny weights: a full line stays full
            }
            else e = EdgesW(nearest, size, maxDist, t0, f);
            e *= min(w, 1.0);
            if (max(e.x, e.y) <= 0.0) return vec2(0.0);
            // Attenuate distant outlines where dust clouds / atmospheric haze wash out local image contrast (particles do not write depth).
            float zC = ViewZAt(nearest, size);
            vec2 stepUv = float(t0) / vec2(size);
            vec3 cL = textureLod(uImage, vUv - vec2(stepUv.x, 0.0), 0.0).rgb;
            vec3 cR = textureLod(uImage, vUv + vec2(stepUv.x, 0.0), 0.0).rgb;
            vec3 cU = textureLod(uImage, vUv - vec2(0.0, stepUv.y), 0.0).rgb;
            vec3 cD = textureLod(uImage, vUv + vec2(0.0, stepUv.y), 0.0).rgb;
            float imgContrast = max(max(length(imgC - cL), length(imgC - cR)), max(length(imgC - cU), length(imgC - cD)));
            float hazeVis = mix(1.0, smoothstep(0.02, 0.12, imgContrast), smoothstep(180.0, 650.0, zC));
            return e * hazeVis;
        }

        void main()
        {
            vec3 c = textureLod(uImage, vUv, 0.0).rgb;
            vec2 edges = Edges(c);
            if (uDebug != 0)
            {
                if (uSplit != 0 && vUv.x < 0.5) { fragColour = vec4(c, 1.0); return; }
                fragColour = vec4(edges.x, edges.y, 0.0, 1.0);
                return;
            }
            float e = max(edges.x, edges.y);
            if (!(uSplit != 0 && vUv.x < 0.5)) c = mix(c, uColour, e * clamp(uStrength, 0.0, 1.0));
            fragColour = vec4(c, 1.0);
        }
        """;
}

/// <summary>The shader's Edges in C#, for the offline check and the fuzz harness: depth z(i, j) on a pixel grid (0 = sky), the same taps,
/// silhouette-safe depth normals, Roberts Cross sum, and reference-distance fade. (i, j) = the centre pixel; columns grow right, rows grow DOWN.</summary>
public static class OutlineMath
{
    public static double Edge(Func<int, int, double> z, int i, int j, int w, int h, double tanHalf, double depthThr, double normalThr,
        int thickness, double maxDepth, double far, double refFar = OutlineShader.ReferenceFar, double thin = 1)
    {
        var (d, n) = Edges(z, i, j, w, h, tanHalf, depthThr, normalThr, thickness, maxDepth, far, refFar, thin);
        return Math.Max(d, n);
    }

    public static (double Depth, double Normal) Edges(Func<int, int, double> z, int i, int j, int w, int h, double tanHalf, double depthThr,
        double normalThr, int thickness, double maxDepth, double far, double refFar = OutlineShader.ReferenceFar, double thin = 1)
    {
        int t = Math.Clamp(thickness, 1, 9);
        double Z(int x, int y)
        {
            double v = z(Math.Clamp(x, 0, w - 1), Math.Clamp(y, 0, h - 1));
            return double.IsFinite(v) && v > 0 ? Math.Max(v, 1e-3) : 0;   // as the shader's InvZ floor (fuzz 2026-11-19)
        }
        static double Inv(double v) => v > 0 ? 1 / v : 0;
        double aspect = w / (double)h;
        System.Numerics.Vector3 P(int x, int y, double zz)
        {
            double u = (Math.Clamp(x, 0, w - 1) + 0.5) / w, v = (Math.Clamp(y, 0, h - 1) + 0.5) / h;
            return new((float)((u * 2 - 1) * aspect * tanHalf * zz), (float)((1 - v * 2) * tanHalf * zz), (float)zz);
        }
        System.Numerics.Vector3 DepthNormal(int x, int y, double zz)
        {
            if (zz <= 0) return default;
            double wc = Inv(zz);
            double zl = Z(x - 1, y), zr = Z(x + 1, y), zu = Z(x, y - 1), zd = Z(x, y + 1);
            double dl = zl > 0 ? Math.Abs(Inv(zl) - wc) : 1e30, dr = zr > 0 ? Math.Abs(Inv(zr) - wc) : 1e30;
            double du = zu > 0 ? Math.Abs(Inv(zu) - wc) : 1e30, dd = zd > 0 ? Math.Abs(Inv(zd) - wc) : 1e30;
            if (Math.Min(dl, dr) > 0.1 * wc || Math.Min(du, dd) > 0.1 * wc) return default;
            var pc = P(x, y, zz);
            var dx = dr < dl ? P(x + 1, y, zr) - pc : pc - P(x - 1, y, zl);
            var dy = dd < du ? P(x, y + 1, zd) - pc : pc - P(x, y - 1, zu);
            var n = System.Numerics.Vector3.Cross(dx, dy);
            float nn = n.LengthSquared();
            if (!float.IsFinite(nn) || nn <= 1e-12f) return default;
            n /= MathF.Sqrt(nn);
            return System.Numerics.Vector3.Dot(n, -pc) < 0 ? -n : n;
        }
        static double NormalDiff(System.Numerics.Vector3 a, System.Numerics.Vector3 b)
        {
            float aa = a.LengthSquared(), bb = b.LengthSquared();
            if (!float.IsFinite(aa) || !float.IsFinite(bb) || aa <= 1e-4f || bb <= 1e-4f) return 0;
            var d = a / MathF.Sqrt(aa) - b / MathF.Sqrt(bb);
            double r = 0.5 * d.LengthSquared();
            return double.IsFinite(r) ? r : 0;
        }

        double maxDist = Math.Min(maxDepth * refFar, far * 0.99);
        double zC = Z(i, j);
        if (zC <= 0 || zC >= maxDist) return (0, 0);
        double zL = Z(i - t, j), zR = Z(i + t, j), zU = Z(i, j - t), zD = Z(i, j + t);
        double wC = Inv(zC);
        double wL = Inv(zL), wR = Inv(zR), wU = Inv(zU), wD = Inv(zD);
        double distFrac = Math.Clamp(zC / Math.Max(maxDist, 1.0), 0, 1);
        double effDepthThr = depthThr * (1.0 + 3.0 * distFrac * distFrac);
        // 0.7.6: hairline cracks (the shader's EdgesAt / CrackFill)
        if ((wC < Math.Min(wL, wR) - effDepthThr * wC && Math.Abs(wL - wR) < 0.25 * (Math.Min(wL, wR) - wC))
            || (wC < Math.Min(wU, wD) - effDepthThr * wC && Math.Abs(wU - wD) < 0.25 * (Math.Min(wU, wD) - wC)))
            return (0, 0);
        double Fill(double w, int px, int py)
        {
            if (w >= wC - effDepthThr * wC) return w;
            double wPast = Inv(Z(px, py));
            return wPast - w > effDepthThr * wC && Math.Abs(wPast - wC) < 0.25 * (wC - w) ? wC + (wPast - wC) * t / (t + 1.0) : w;
        }
        wL = Fill(wL, i - t - 1, j); wR = Fill(wR, i + t + 1, j); wU = Fill(wU, i, j - t - 1); wD = Fill(wD, i, j + t + 1);
        double lap = Math.Abs(wL + wR + wU + wD - 4 * wC) / wC;
        double slope = 0.5 * Math.Max(Math.Abs(wR - wL), Math.Abs(wD - wU)) / wC;   // 0.7.6: the shader's grazing-ground threshold
        double graze = effDepthThr + OutlineShader.Graze * slope;
        double depthE = Smooth(graze, 1.5 * graze, lap);
        if (Math.Abs(wL - wC) > effDepthThr * wC && Math.Abs(wR - wC) > effDepthThr * wC
            && Math.Abs(wU - wC) > effDepthThr * wC && Math.Abs(wD - wC) > effDepthThr * wC)
            depthE *= 1.0 - Smooth(180.0, 550.0, zC);
        double normalE = 0;
        double creaseFade = 1.0 - Smooth(180.0, 650.0, zC);
        if (normalThr > 0 && creaseFade > 0)
        {
            double zRD = Z(i + t, j + t);
            if (Math.Min(Math.Min(zR, zD), zRD) > 0)
            {
                var n00 = DepthNormal(i, j, zC);
                var n10 = DepthNormal(i + t, j, zR);
                var n01 = DepthNormal(i, j + t, zD);
                var n11 = DepthNormal(i + t, j + t, zRD);
                double fold = NormalDiff(n00, n11) + NormalDiff(n10, n01);
                if (double.IsFinite(fold)) normalE = Smooth(normalThr, 1.5 * normalThr + 1e-5, fold) * creaseFade;
            }
        }
        double jump = effDepthThr * wC;
        bool thinX = (wL - wC) * (wR - wC) > 0 && Math.Min(Math.Abs(wL - wC), Math.Abs(wR - wC)) > jump;
        bool thinY = (wU - wC) * (wD - wC) > 0 && Math.Min(Math.Abs(wU - wC), Math.Abs(wD - wC)) > jump;
        double thinK = thinX || thinY ? Math.Clamp(double.IsFinite(thin) ? thin : 1, 0, 1) : 1;
        double fade = (1.0 - Smooth(maxDist * 0.55, maxDist, zC)) * thinK;
        return (depthE * fade, normalE * fade);
    }

    /// <summary>0.7.6: the line width in depth pixels the shader draws: the setting (1080p pixels), times depth height / 1080 when it scales with
    /// the screen, kept to 0.25..8; NaN or not positive draws 1 pixel, a huge one 8.</summary>
    public static double Width(double setting, bool scaleWithScreen, int depthHeight)
    {
        double w = setting * (scaleWithScreen && depthHeight > 0 ? depthHeight / 1080.0 : 1.0);
        return setting > 0 ? Math.Clamp(double.IsNaN(w) ? 8.0 : w, 0.25, 8.0) : 1.0;   // a NaN or <= 0 setting: 1 px; a huge one (infinity too): 8
    }

    /// <summary>0.7.6: the shader's Edges for a fractional width: whole taps t0 = floor(w) (at least 1) and t0 + 1 blended by the fraction, and
    /// the coverage times min(w, 1) under one pixel.</summary>
    public static (double Depth, double Normal) Blend(Func<int, (double Depth, double Normal)> at, double width)
    {
        double w = width > 0 ? Math.Clamp(width, 0.25, 8.0) : 1.0;
        int t0 = Math.Max(1, (int)Math.Floor(w));
        double f = w >= 1 ? Math.Clamp(w - t0, 0, 1) : 0;
        var e = at(t0);
        if (f > 0.001)
        {
            var e1 = at(t0 + 1);
            e = (e.Depth + (e1.Depth - e.Depth) * f, e.Normal + (e1.Normal - e.Normal) * f);
        }
        double cover = Math.Min(w, 1.0);
        return (e.Depth * cover, e.Normal * cover);
    }

    /// <summary>0.7.6: Smooth lines: the edge at a screen position (x, y in depth pixels, centres at k + 0.5) as the shader takes it: the four
    /// nearest depth pixels' edges weighted bilinearly by where the position falls between their centres (weights under 0.002 skipped).</summary>
    public static (double Depth, double Normal) Bilinear(Func<int, int, (double Depth, double Normal)> at, double x, double y, int w, int h)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y) || w <= 0 || h <= 0) return (0, 0);
        double px = x - 0.5, py = y - 0.5;
        int cx = (int)Math.Floor(Math.Clamp(px, -1, w)), cy = (int)Math.Floor(Math.Clamp(py, -1, h));
        double fx = Math.Clamp(px - Math.Floor(px), 0, 1), fy = Math.Clamp(py - Math.Floor(py), 0, 1);
        if (px < -1 || px > w) fx = 0;
        if (py < -1 || py > h) fy = 0;
        double d = 0, n = 0, used = 0;
        void Add(double wt, int i, int j)
        {
            if (wt <= 0.002) return;
            var e = at(Math.Clamp(i, 0, w - 1), Math.Clamp(j, 0, h - 1));
            d += wt * e.Depth; n += wt * e.Normal; used += wt;
        }
        Add((1 - fx) * (1 - fy), cx, cy);
        Add(fx * (1 - fy), cx + 1, cy);
        Add((1 - fx) * fy, cx, cy + 1);
        Add(fx * fy, cx + 1, cy + 1);
        used = Math.Max(used, 1e-6);   // the skipped tiny weights: a full line stays full
        return (d / used, n / used);
    }

    /// <summary>GLSL smoothstep (supports reversed edges e0 &gt; e1 for fade-out).</summary>
    public static double Smooth(double e0, double e1, double x)
    {
        if (e0 == e1) return x < e0 ? 0 : 1;
        double k = Math.Clamp((x - e0) / (e1 - e0), 0, 1);
        return k * k * (3 - 2 * k);
    }
}
