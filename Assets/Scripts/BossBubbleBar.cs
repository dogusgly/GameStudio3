using UnityEngine;

// Boss health shown as a row of bubbles floating over the boss's upper body (follows it everywhere).
// One bubble per hit point: a hit pops the bubble and leaves a faint empty ring. Below half health the
// remaining bubbles turn red and throb. Replaces the old HUD panel.
public class BossBubbleBar : MonoBehaviour
{
    const float Spacing = 0.5f;         // World units between bubble centres
    const float BubbleSize = 0.42f;     // Bubble diameter in world units
    const float PopTime = 0.28f;
    const int SortingOrder = 60;

    private static readonly Color FullTint = new Color(1f, 0.74f, 0.68f, 0.95f);
    private static readonly Color RageTint = new Color(1f, 0.32f, 0.28f, 1f);
    private static readonly Color EmptyTint = new Color(0.8f, 0.95f, 1f, 0.3f);

    private static Sprite bubbleSprite;

    private BossAI boss;
    private SpriteRenderer[] bubbles;
    private float[] popTimer;
    private int shown;
    private float topOffset;
    private float hideTime = float.PositiveInfinity;

    public static BossBubbleBar Create(BossAI target)
    {
        var go = new GameObject("Boss Bubbles");
        var bar = go.AddComponent<BossBubbleBar>();
        bar.Init(target);
        return bar;
    }

    void Init(BossAI target)
    {
        boss = target;

        // Sit just above the top of the boss's body. The hitbox hugs the body; sprite bounds include
        // transparent padding and would float the bubbles far above the shark.
        float top = boss.transform.position.y + 1f;
        Collider col = boss.GetComponent<Collider>();
        if (col != null) top = col.bounds.max.y;
        else
        {
            SpriteRenderer sr = boss.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) top = sr.bounds.max.y;
        }
        topOffset = top - boss.transform.position.y + 0.2f;

        int n = Mathf.Max(1, boss.MaxHealth);
        bubbles = new SpriteRenderer[n];
        popTimer = new float[n];
        for (int i = 0; i < n; i++)
        {
            var b = new GameObject("Bubble " + (i + 1));
            b.transform.SetParent(transform, false);
            var r = b.AddComponent<SpriteRenderer>();
            r.sprite = GetBubbleSprite();
            r.sortingOrder = SortingOrder;
            r.color = FullTint;
            float scale = BubbleSize / r.sprite.bounds.size.x;
            b.transform.localScale = Vector3.one * scale;
            bubbles[i] = r;
        }
        shown = n;
        Follow();
    }

    void LateUpdate()
    {
        if (boss == null) { Destroy(gameObject); return; }
        if (Time.time >= hideTime) { Destroy(gameObject); return; }

        int health = Mathf.Clamp(boss.health, 0, bubbles.Length);
        for (int i = health; i < shown; i++) popTimer[i] = PopTime;   // These just popped
        shown = Mathf.Min(shown, health);
        if (health == 0 && float.IsPositiveInfinity(hideTime)) hideTime = Time.time + 0.6f;

        Follow();

        bool rage = health * 2 <= bubbles.Length;
        float t = Time.time;
        float baseScale = BubbleSize / bubbles[0].sprite.bounds.size.x;
        for (int i = 0; i < bubbles.Length; i++)
        {
            SpriteRenderer r = bubbles[i];
            if (i < health)
            {
                float throb = rage ? 1f + Mathf.Sin(t * 9f + i) * 0.09f : 1f;
                r.color = rage ? RageTint : FullTint;
                r.transform.localScale = Vector3.one * (baseScale * throb);
            }
            else if (popTimer[i] > 0f)
            {
                popTimer[i] -= Time.deltaTime;
                float k = 1f - Mathf.Clamp01(popTimer[i] / PopTime);          // 0 -> 1 over the pop
                Color c = Color.Lerp(Color.white, EmptyTint, k);
                c.a = Mathf.Lerp(1f, EmptyTint.a, k);
                r.color = c;
                r.transform.localScale = Vector3.one * (baseScale * Mathf.Lerp(1f, 1.7f, Mathf.Sin(k * Mathf.PI * 0.5f)));
            }
            else
            {
                r.color = EmptyTint;
                r.transform.localScale = Vector3.one * (baseScale * 0.55f);
            }
        }
    }

    // Row hovers over the boss, each bubble bobbing a little and the row gently arched
    void Follow()
    {
        transform.position = boss.transform.position + Vector3.up * topOffset;
        int n = bubbles.Length;
        float t = Time.time;
        for (int i = 0; i < n; i++)
        {
            float x = (i - (n - 1) * 0.5f) * Spacing;
            float norm = n > 1 ? (i - (n - 1) * 0.5f) / ((n - 1) * 0.5f) : 0f;
            float arch = (1f - norm * norm) * 0.12f;
            float bob = Mathf.Sin(t * 1.7f + i * 0.8f) * 0.045f;
            bubbles[i].transform.localPosition = new Vector3(x, arch + bob, 0f);
        }
    }

    // Soft see-through ball: bright rim, faint body, small glint top-left
    static Sprite GetBubbleSprite()
    {
        if (bubbleSprite != null) return bubbleSprite;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / c, dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = Mathf.Clamp01((1f - r) / 0.06f);                         // Soft outer edge
                float rim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.88f) / 0.1f);           // Bright ring
                float body = r < 0.9f ? 0.2f * (0.5f + 0.5f * r) : 0f;
                float gx = dx + 0.38f, gy = dy - 0.4f;                                  // Glint
                float glint = Mathf.Clamp01(1f - Mathf.Sqrt(gx * gx * 1.6f + gy * gy * 3.2f) / 0.22f);
                float a = Mathf.Clamp01(Mathf.Max(rim * 0.95f, body) + glint) * edge;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        bubbleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        bubbleSprite.name = "BossBubble";
        return bubbleSprite;
    }
}
