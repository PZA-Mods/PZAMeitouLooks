// PZA's Post-FX for Meitou (0.9.0). Author: PZA. Licence: GPLv3 or later.
// Procedural SIGGRAPH-grade 3D Color Grading LUTs (256x16 = 16^3 strip) built in Oklab / AgX color math,
// plus zero-dependency PNG strip LUT loader for user-dropped <modFolder>/luts/*.png (256x16 or 1024x32).
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using Meitou.Modding;

namespace PZA.Looks.Meitou;

/// <summary>One built-in or custom LUT preset's settings.</summary>
public sealed record LutLook(
    string Name,
    string LutId,          // key into LutLibrary (built-in id or "custom")
    float Temperature = 0f,
    float Saturation = 1f,
    float Strength = 1f);

public static class Luts
{
    public const string CustomFileId = "custom";
    public const string CustomFilePreset = "PZA LUT - Custom (.png)";

    public static readonly LutLook[] All =
    [
        new("PZA LUT - Kodak Desert", "kodak-desert", 0.04f, 1.06f, 0.85f),
        new("PZA LUT - Bleach Bypass", "bleach-bypass", 0f, 0.72f, 0.90f),
        new("PZA LUT - Technicolor 2-Strip", "technicolor-2", 0f, 1.15f, 0.85f),
        new("PZA LUT - Stalker Overcast", "stalker-overcast", -0.06f, 0.85f, 0.90f),
        new("PZA LUT - Cyberpunk Neon", "cyberpunk-neon", -0.04f, 1.22f, 0.85f),
        new("PZA LUT - Fuji Velvia", "fuji-velvia", 0.02f, 1.18f, 0.80f),
        new("PZA LUT - Amber Night", "amber-night", 0f, 1.0f, 0.95f),
        new("PZA LUT - Thermal", "thermal", 0f, 1.0f, 1.0f),
        new(CustomFilePreset, CustomFileId, 0f, 1.0f, 1.0f),
    ];

    public static readonly string[] Names = [Looks.Off, .. All.Select(l => l.Name), Looks.Custom];

    public static LutLook? Find(string? name) => All.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.Ordinal));
}

public static class LutLibrary
{
    public const int BuiltInSize = 16;

    sealed class Entry(PostTexture tex, int size)
    {
        public readonly PostTexture Texture = tex;
        public readonly int Size = size;
    }

    static readonly object s_lock = new();
    static readonly Dictionary<string, Entry> s_cache = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, string> s_userFiles = new(StringComparer.OrdinalIgnoreCase);
    static string? s_modFolder;
    static string? s_activeUserFile;

    public static string? ActiveUserFile => s_activeUserFile;

    /// <summary>Scans &lt;modFolder&gt;\luts\*.png for user-supplied 256x16 or 1024x32 strip LUTs.</summary>
    public static int ScanFolder(string modFolder)
    {
        lock (s_lock)
        {
            s_modFolder = modFolder;
            s_userFiles.Clear();
            string dir = Path.Combine(modFolder, "luts");
            if (!Directory.Exists(dir)) return 0;
            foreach (string file in Directory.GetFiles(dir, "*.png").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                string stem = Path.GetFileNameWithoutExtension(file);
                if (!string.IsNullOrWhiteSpace(stem)) s_userFiles[stem] = file;
            }
            if (s_activeUserFile is null || !s_userFiles.ContainsKey(s_activeUserFile))
                s_activeUserFile = s_userFiles.Keys.FirstOrDefault();
            return s_userFiles.Count;
        }
    }

    public static IReadOnlyList<string> UserLutNames
    {
        get { lock (s_lock) return [.. s_userFiles.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)]; }
    }

    /// <summary>Selects a scanned user .png LUT by stem name (used by console `postfx lut &lt;name&gt;`).</summary>
    public static bool SelectUserLut(string name)
    {
        lock (s_lock)
        {
            if (s_modFolder is not null) ScanFolder(s_modFolder);
            if (!s_userFiles.ContainsKey(name)) return false;
            s_activeUserFile = name;
            s_cache.Remove(Luts.CustomFileId);
            return true;
        }
    }

    /// <summary>Returns the PostTexture and cube dimension N (16 or 32) for a LUT id. Never throws.</summary>
    public static (PostTexture Texture, int Size) Get(string lutId)
    {
        lock (s_lock)
        {
            if (s_cache.TryGetValue(lutId, out var hit)) return (hit.Texture, hit.Size);
            Entry made = string.Equals(lutId, Luts.CustomFileId, StringComparison.OrdinalIgnoreCase)
                ? LoadUserOrIdentity()
                : BuildBuiltIn(lutId);
            s_cache[lutId] = made;
            return (made.Texture, made.Size);
        }
    }

    static Entry LoadUserOrIdentity()
    {
        if (s_activeUserFile is not null && s_userFiles.TryGetValue(s_activeUserFile, out string? path) && File.Exists(path))
        {
            if (TryLoadStripPng(path, out var pixels, out int size))
            {
                var tex = new PostTexture(size * size, size, PostTextureFormat.Rgba8, PostTextureFilter.Linear);
                tex.SetPixels(pixels);
                Log.Line($"lut: loaded custom PNG '{Path.GetFileName(path)}' ({size * size}x{size}, {size}^3)");
                return new Entry(tex, size);
            }
            Log.Line($"lut: could not load '{Path.GetFileName(path)}' (need 8-bit RGB/RGBA PNG of 256x16 or 1024x32); using identity");
        }
        return BuildBuiltIn("identity");
    }

    static Entry BuildBuiltIn(string id)
    {
        const int N = BuiltInSize;
        byte[] rgba = new byte[N * N * N * 4];
        Func<Vector3, Vector3> grade = id.ToLowerInvariant() switch
        {
            "kodak-desert" => GradeKodakDesert,
            "bleach-bypass" => GradeBleachBypass,
            "technicolor-2" => GradeTechnicolor2,
            "stalker-overcast" => GradeStalkerOvercast,
            "cyberpunk-neon" => GradeCyberpunkNeon,
            "fuji-velvia" => GradeFujiVelvia,
            "amber-night" => GradeAmberNight,
            "thermal" => GradeThermal,
            _ => static c => c,
        };
        for (int g = 0; g < N; g++)
        {
            float gf = g / (float)(N - 1);
            for (int b = 0; b < N; b++)
            {
                float bf = b / (float)(N - 1);
                for (int r = 0; r < N; r++)
                {
                    float rf = r / (float)(N - 1);
                    var o = grade(new Vector3(rf, gf, bf));
                    int x = b * N + r;
                    int idx = (g * (N * N) + x) * 4;
                    rgba[idx + 0] = ToByte(o.X);
                    rgba[idx + 1] = ToByte(o.Y);
                    rgba[idx + 2] = ToByte(o.Z);
                    rgba[idx + 3] = 255;
                }
            }
        }
        var tex = new PostTexture(N * N, N, PostTextureFormat.Rgba8, PostTextureFilter.Linear);
        tex.SetPixels(rgba);
        return new Entry(tex, N);
    }

    static byte ToByte(float v) => (byte)Math.Clamp((int)MathF.Round(Math.Clamp(v, 0f, 1f) * 255f), 0, 255);

    // ---- Oklab / Oklch perceptual color space (Bjorn Ottosson 2020) & filmic curve helpers ------------------------------------------------
    static float SrgbToLinear(float c) => c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
    static float LinearToSrgb(float c) => c <= 0.0031308f ? c * 12.92f : 1.055f * MathF.Pow(Math.Max(c, 0f), 1f / 2.4f) - 0.055f;

    static Vector3 SrgbToOklab(Vector3 srgb)
    {
        float r = SrgbToLinear(Math.Clamp(srgb.X, 0f, 1f));
        float g = SrgbToLinear(Math.Clamp(srgb.Y, 0f, 1f));
        float b = SrgbToLinear(Math.Clamp(srgb.Z, 0f, 1f));
        float l = MathF.Cbrt(Math.Max(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b, 0f));
        float m = MathF.Cbrt(Math.Max(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b, 0f));
        float s = MathF.Cbrt(Math.Max(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b, 0f));
        return new Vector3(
            0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
            1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s,
            0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    static Vector3 OklabToSrgb(Vector3 lab)
    {
        float l_ = lab.X + 0.3963377774f * lab.Y + 0.2158037573f * lab.Z;
        float m_ = lab.X - 0.1055613458f * lab.Y - 0.0638541728f * lab.Z;
        float s_ = lab.X - 0.0894841775f * lab.Y - 1.2914855480f * lab.Z;
        float l = l_ * l_ * l_, m = m_ * m_ * m_, s = s_ * s_ * s_;
        float r = +4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s;
        float g = -1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s;
        float b = -0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s;
        return new Vector3(LinearToSrgb(Math.Clamp(r, 0f, 1f)), LinearToSrgb(Math.Clamp(g, 0f, 1f)), LinearToSrgb(Math.Clamp(b, 0f, 1f)));
    }

    static float SCurve(float x, float contrast)
    {
        x = Math.Clamp(x, 0f, 1f);
        float s = x * x * (3f - 2f * x);
        return Math.Clamp(x + (s - x) * contrast, 0f, 1f);
    }

    // 1. Kodak Desert: warm golden-ochre mids, cool slate-teal deep shadows, soft AgX-style highlight desaturation
    static Vector3 GradeKodakDesert(Vector3 c)
    {
        var lab = SrgbToOklab(c);
        float L = SCurve(lab.X, 0.32f);
        float shadow = Math.Clamp(1f - L * 2.2f, 0f, 1f);
        float mid = MathF.Sin(L * MathF.PI);
        float hi = Math.Clamp((L - 0.72f) / 0.28f, 0f, 1f);
        float a = lab.Y + 0.012f * mid - 0.014f * shadow;
        float b = lab.Z + 0.024f * mid - 0.018f * shadow;
        // AgX-like highlight rolloff toward soft warm white
        float chromaKeep = 1f - 0.38f * hi * hi;
        return OklabToSrgb(new Vector3(L, a * chromaKeep, b * chromaKeep));
    }

    // 2. Bleach Bypass: high-contrast silver-retention cinema stock (desaturated mids, deep blacks, steel highlights)
    static Vector3 GradeBleachBypass(Vector3 c)
    {
        var lab = SrgbToOklab(c);
        float L = SCurve(lab.X, 0.72f);
        L = Math.Clamp((L - 0.04f) * 1.06f, 0f, 1f);
        float a = lab.Y * 0.48f - 0.004f * (1f - L);
        float b = lab.Z * 0.52f - 0.008f * (1f - L) + 0.006f * L;
        return OklabToSrgb(new Vector3(L, a, b));
    }

    // 3. Technicolor 2-Strip: classic crimson-red & cyan-teal vintage print
    static Vector3 GradeTechnicolor2(Vector3 c)
    {
        float r = SCurve(c.X, 0.25f);
        float g = SCurve(c.Y, 0.25f);
        float b = SCurve(c.Z, 0.25f);
        float cy = 0.55f * g + 0.45f * b;
        return new Vector3(
            Math.Clamp(r * 1.06f - 0.05f * cy, 0f, 1f),
            Math.Clamp(0.88f * cy + 0.14f * g, 0f, 1f),
            Math.Clamp(0.92f * cy + 0.08f * b - 0.04f * r, 0f, 1f));
    }

    // 4. Stalker Overcast: muted olive-slate wasteland atmosphere
    static Vector3 GradeStalkerOvercast(Vector3 c)
    {
        var lab = SrgbToOklab(c);
        float L = SCurve(lab.X, 0.35f) * 0.96f + 0.015f;
        float a = lab.Y * 0.65f - 0.014f;
        float b = lab.Z * 0.70f + 0.010f * MathF.Sin(L * MathF.PI) - 0.010f * (1f - L);
        return OklabToSrgb(new Vector3(L, a, b));
    }

    // 5. Cyberpunk Neon: deep indigo shadows, electric cyan/magenta split-tone, boosted Oklch chroma
    static Vector3 GradeCyberpunkNeon(Vector3 c)
    {
        var lab = SrgbToOklab(c);
        float L = SCurve(lab.X, 0.45f);
        float shadow = Math.Clamp(1f - L * 1.9f, 0f, 1f);
        float hi = Math.Clamp((L - 0.45f) * 1.8f, 0f, 1f);
        float a = lab.Y * 1.28f + 0.032f * hi - 0.022f * shadow;
        float b = lab.Z * 1.22f - 0.045f * shadow - 0.015f * hi;
        return OklabToSrgb(new Vector3(L, a, b));
    }

    // 6. Fuji Velvia: vivid perceptual slide film with rich emerald & sunset amber separation
    static Vector3 GradeFujiVelvia(Vector3 c)
    {
        var lab = SrgbToOklab(c);
        float L = SCurve(lab.X, 0.38f);
        float hi = Math.Clamp((L - 0.78f) / 0.22f, 0f, 1f);
        float boost = 1.28f * (1f - 0.35f * hi * hi);
        return OklabToSrgb(new Vector3(L, lab.Y * boost + 0.005f, lab.Z * boost + 0.008f));
    }

    // 7. Amber Night: monochrome phosphor amber low-light / desert night vision
    static Vector3 GradeAmberNight(Vector3 c)
    {
        float y = 0.2126f * c.X + 0.7152f * c.Y + 0.0722f * c.Z;
        float g = SCurve(MathF.Pow(Math.Clamp(y, 0f, 1f), 0.85f), 0.35f);
        return new Vector3(
            Math.Clamp(g * 1.05f, 0f, 1f),
            Math.Clamp(MathF.Pow(g, 1.35f) * 0.72f, 0f, 1f),
            Math.Clamp(MathF.Pow(g, 2.2f) * 0.18f, 0f, 1f));
    }

    // 8. Thermal: false-color IR heat ramp (deep indigo -> blue -> magenta -> orange -> yellow -> white)
    static Vector3 GradeThermal(Vector3 c)
    {
        float t = Math.Clamp(0.2126f * c.X + 0.7152f * c.Y + 0.0722f * c.Z, 0f, 1f);
        ReadOnlySpan<Vector3> stops =
        [
            new(0.04f, 0.02f, 0.14f),
            new(0.10f, 0.18f, 0.68f),
            new(0.68f, 0.08f, 0.52f),
            new(0.96f, 0.42f, 0.04f),
            new(1.00f, 0.92f, 0.20f),
            new(1.00f, 1.00f, 1.00f),
        ];
        float s = t * (stops.Length - 1);
        int i = Math.Clamp((int)MathF.Floor(s), 0, stops.Length - 2);
        return Vector3.Lerp(stops[i], stops[i + 1], s - i);
    }

    // ---- Minimal pure-C# 8-bit RGB/RGBA PNG reader for 256x16 and 1024x32 strip LUTs (zero external deps) ---------------------------------
    public static bool TryLoadStripPng(string path, out byte[] rgba, out int cubeSize)
    {
        rgba = [];
        cubeSize = 0;
        try
        {
            byte[] file = File.ReadAllBytes(path);
            return TryDecodeStripPng(file, out rgba, out cubeSize);
        }
        catch { return false; }
    }

    public static bool TryDecodeStripPng(ReadOnlySpan<byte> file, out byte[] rgba, out int cubeSize)
    {
        rgba = [];
        cubeSize = 0;
        if (file.Length < 33) return false;
        ReadOnlySpan<byte> sig = [137, 80, 78, 71, 13, 10, 26, 10];
        if (!file[..8].SequenceEqual(sig)) return false;

        int pos = 8, width = 0, height = 0, bitDepth = 0, colorType = 0;
        using var idat = new MemoryStream();
        while (pos + 12 <= file.Length)
        {
            uint len = BinaryPrimitives.ReadUInt32BigEndian(file.Slice(pos, 4));
            uint type = BinaryPrimitives.ReadUInt32BigEndian(file.Slice(pos + 4, 4));
            if (len > (uint)(file.Length - pos - 12)) return false;
            var data = file.Slice(pos + 8, (int)len);
            pos += 12 + (int)len;

            if (type == 0x49484452) // IHDR
            {
                if (data.Length < 13) return false;
                width = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(0, 4));
                height = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(4, 4));
                bitDepth = data[8];
                colorType = data[9];
                if (data[10] != 0 || data[11] != 0 || data[12] != 0) return false; // standard deflate, no interlace
            }
            else if (type == 0x49444154) // IDAT
            {
                idat.Write(data);
            }
            else if (type == 0x49454E44) // IEND
            {
                break;
            }
        }

        if (bitDepth != 8 || (colorType != 2 && colorType != 6)) return false;
        if (!((width == 256 && height == 16) || (width == 1024 && height == 32))) return false;
        cubeSize = height;

        int bpp = colorType == 6 ? 4 : 3;
        int stride = width * bpp;
        byte[] raw = new byte[height * (stride + 1)];
        idat.Position = 0;
        using (var zs = new ZLibStream(idat, CompressionMode.Decompress))
        {
            int got = 0;
            while (got < raw.Length)
            {
                int n = zs.Read(raw, got, raw.Length - got);
                if (n <= 0) return false;
                got += n;
            }
        }

        byte[] prev = new byte[stride];
        byte[] cur = new byte[stride];
        rgba = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            int rowOff = y * (stride + 1);
            byte filter = raw[rowOff];
            for (int i = 0; i < stride; i++)
            {
                byte x = raw[rowOff + 1 + i];
                byte a = i >= bpp ? cur[i - bpp] : (byte)0;
                byte b = prev[i];
                byte c = i >= bpp ? prev[i - bpp] : (byte)0;
                cur[i] = filter switch
                {
                    0 => x,
                    1 => (byte)(x + a),
                    2 => (byte)(x + b),
                    3 => (byte)(x + ((a + b) >> 1)),
                    4 => (byte)(x + Paeth(a, b, c)),
                    _ => x,
                };
            }
            for (int x = 0; x < width; x++)
            {
                int si = x * bpp, di = (y * width + x) * 4;
                rgba[di + 0] = cur[si + 0];
                rgba[di + 1] = cur[si + 1];
                rgba[di + 2] = cur[si + 2];
                rgba[di + 3] = bpp == 4 ? cur[si + 3] : (byte)255;
            }
            (prev, cur) = (cur, prev);
        }
        return true;
    }

    static byte Paeth(byte a, byte b, byte c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : (pb <= pc ? b : c);
    }
}
