using UnityEngine;

// One smooth, round bubble look for every bubble particle (breathing, dash, splash).
// The scenes used Unity's built-in default particle material, which rendered as hard squares.
// This builds a high-resolution bubble texture (thin bright rim, faint body, small highlight) at runtime.
public static class BubbleFX
{
    private static Material material;
    private static Texture2D texture;

    public static Material Material
    {
        get
        {
            if (material != null) return material;
            // Sprites/Default is always included in builds, supports vertex colour (particle tint/fade) and alpha blending
            material = new Material(Shader.Find("Sprites/Default")) { name = "Bubble (runtime)" };
            material.mainTexture = Texture();
            return material;
        }
    }

    public static void Apply(ParticleSystemRenderer renderer)
    {
        if (renderer != null) renderer.sharedMaterial = Material;
    }

    static Texture2D Texture()
    {
        if (texture != null) return texture;

        const int n = 128;
        texture = new Texture2D(n, n, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "Bubble (runtime)"
        };

        Color32[] px = new Color32[n * n];
        float half = n * 0.5f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                float edge = 1f - Mathf.SmoothStep(0.94f, 1f, r);                              // Soft outer edge, no stair-steps
                float rim = Mathf.SmoothStep(0.70f, 0.90f, r) * edge * 0.85f;                  // Bright thin ring
                float body = (1f - Mathf.SmoothStep(0.0f, 0.9f, r)) * 0.10f + 0.06f;           // Faint see-through inside
                float hx = dx + 0.38f, hy = dy - 0.38f;
                float highlight = (1f - Mathf.SmoothStep(0.05f, 0.22f, Mathf.Sqrt(hx * hx + hy * hy))) * 0.95f;

                float a = Mathf.Clamp01(Mathf.Max(rim, body * edge, highlight * edge));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        texture.SetPixels32(px);
        texture.Apply(true);
        return texture;
    }
}
