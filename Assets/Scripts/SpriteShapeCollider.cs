using UnityEngine;

// Builds solid collision boxes that follow a sprite's silhouette: the sprite is cut into horizontal bands
// and each band gets one box covering its opaque pixels. Needs a readable sprite texture
// (the ReefSpriteImporter sets that) and the SpriteRenderer's flipX set BEFORE this is added.
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteShapeCollider : MonoBehaviour
{
    public int bands = 8;
    [Range(0.5f, 1f)] public float shrink = 0.94f;   // Slightly inside the art, so grazing a corner doesn't snag
    public float depth = 1.5f;

    void Awake()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Sprite sprite = sr.sprite;
        if (sprite == null || !sprite.texture.isReadable) return;

        Rect rect = sprite.rect;
        int w = Mathf.RoundToInt(rect.width), h = Mathf.RoundToInt(rect.height);
        int ox = Mathf.RoundToInt(rect.x), oy = Mathf.RoundToInt(rect.y);
        Color32[] px = sprite.texture.GetPixels32();
        int texW = sprite.texture.width;
        float ppu = sprite.pixelsPerUnit;
        float flip = sr.flipX ? -1f : 1f;

        int bandCount = Mathf.Max(1, bands);
        for (int b = 0; b < bandCount; b++)
        {
            int y0 = b * h / bandCount, y1 = (b + 1) * h / bandCount; // [y0, y1)
            int minX = w, maxX = -1;
            for (int y = y0; y < y1; y++)
            {
                int row = (oy + y) * texW + ox;
                for (int x = 0; x < w; x++)
                {
                    if (px[row + x].a < 128) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                }
            }
            if (maxX < minX) continue;

            // Pixel -> local units, relative to the sprite pivot
            float cx = ((minX + maxX + 1) * 0.5f - sprite.pivot.x) / ppu * flip;
            float cy = ((y0 + y1) * 0.5f - sprite.pivot.y) / ppu;
            float sx = (maxX - minX + 1) / ppu * shrink;
            float sy = (y1 - y0) / ppu + 0.01f;

            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(cx, cy, 0f);
            box.size = new Vector3(sx, sy, depth);
        }
    }
}
