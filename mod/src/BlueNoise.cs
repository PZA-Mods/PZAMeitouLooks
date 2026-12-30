// PZA's Post-FX for Meitou (0.9.0). Author: PZA. Licence: GPLv3 or later.
// 64x64 toroidal Ulichney Void-and-Cluster Blue Noise (sigma = 1.5, uniform 16/bin, mean = 127.5) uploaded once via Meitou's
// PostTexture (R8, Nearest). Used by PixelShader (DitherMode = 3), NoirShader (spatiotemporal golden-ratio anti-banding),
// LutShader (anti-banding), and ScreenShader (organic film grain).
using Meitou.Modding;

namespace PZA.Looks.Meitou;

public static class BlueNoise
{
    public const int Size = 64;
    static byte[]? s_bytes;
    static PostTexture? s_texture;
    static readonly object s_lock = new();

    /// <summary>Raw 64x64 row-major R8 Void-and-Cluster Blue Noise bytes (4096 bytes, exact uniform histogram).</summary>
    public static byte[] Bytes => s_bytes ??= Convert.FromBase64String(Data);

    /// <summary>Shared mod-owned PostTexture bound to uBlueNoise in PostPass.Prepare.</summary>
    public static PostTexture Texture
    {
        get
        {
            if (s_texture is not null) return s_texture;
            lock (s_lock)
            {
                if (s_texture is not null) return s_texture;
                var tex = new PostTexture(Size, Size, PostTextureFormat.R8, PostTextureFilter.Nearest);
                tex.SetPixels(Bytes);
                return s_texture = tex;
            }
        }
    }

    /// <summary>CPU lookup in [0, 1) at wrapped integer coordinates (for reference & offline tests).</summary>
    public static float At(int x, int y) => (Bytes[((y & 63) << 6) | (x & 63)] + 0.5f) / 256f;

    static readonly string Data =
        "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";
}
