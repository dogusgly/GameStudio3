using UnityEngine;

// Makes an item glow in the dark (pearls, oxygen tanks, the Dark Chaser's lure).
// Adds a soft light halo and draws the item's own sprites above the darkness overlay.
// Only switches on in scenes that have a DarknessOverlay, so Level 1 prefabs stay unchanged.
public class GlowLight : MonoBehaviour
{
    public Color glowColor = new Color(0.55f, 0.85f, 1f, 1f);
    public float radius = 1.6f;              // Halo radius in world units
    [Range(0f, 1f)] public float intensity = 0.7f;
    public float pulseSpeed = 3f;            // Match FloatingItem / PearlShine for a synced "breath"
    [Range(0f, 1f)] public float pulseAmount = 0.25f;
    public Vector3 offset = Vector3.zero;

    public bool onlyInDarkLevels = true;
    public bool drawItemAboveDarkness = true; // false = only the halo shows (used for the lure)
    public int itemSortingOrder = 105;
    public int glowSortingOrder = 110;

    [Tooltip("Also lights up the darkness around the item (world units). 0 = only the halo.")]
    public float revealRadius = 0f;

    [Tooltip("Halo stays invisible until the player's light circle or lantern beam reaches the item.")]
    public bool hideUntilLit = false;

    [Tooltip("The item's own sprites are fully invisible until the player's light circle or lantern beam reaches them.")]
    public bool hideItemUntilLit = false;

    private SpriteRenderer[] itemSprites;
    private float[] itemAlpha;

    public static readonly System.Collections.Generic.List<GlowLight> Active = new System.Collections.Generic.List<GlowLight>();

    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    private SpriteRenderer glow;
    private float phase;
    private Vector2 startScale = Vector2.one;

    void Start()
    {
        if (onlyInDarkLevels && DarknessOverlay.Instance == null)
        {
            enabled = false;
            return;
        }

        phase = Random.Range(0f, Mathf.PI * 2f);
        Vector3 s = transform.lossyScale;
        startScale = new Vector2(Mathf.Max(Mathf.Abs(s.x), 0.001f), Mathf.Max(Mathf.Abs(s.y), 0.001f));

        if (drawItemAboveDarkness)
        {
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
            {
                sr.sortingOrder = Mathf.Max(sr.sortingOrder, itemSortingOrder);
            }
        }

        if (hideItemUntilLit)
        {
            itemSprites = GetComponentsInChildren<SpriteRenderer>(); // Before the halo exists, so it isn't included
            itemAlpha = new float[itemSprites.Length];
            for (int i = 0; i < itemSprites.Length; i++) itemAlpha[i] = itemSprites[i].color.a;
        }

        GameObject g = new GameObject("Glow");
        g.transform.SetParent(transform, false);
        g.transform.localPosition = offset + new Vector3(0f, 0f, -1.05f); // In front of the overlay
        glow = g.AddComponent<SpriteRenderer>();
        glow.sprite = LightTextures.Glow();
        glow.sortingOrder = glowSortingOrder;
    }

    void LateUpdate()
    {
        if (glow == null) return;

        if (itemSprites != null && DarknessOverlay.Instance != null)
        {
            // Runs after other scripts' Update (PearlShine rewrites the colour every frame), so the alpha sticks
            float lit = DarknessOverlay.Instance.LightAt(transform.position + offset);
            for (int i = 0; i < itemSprites.Length; i++)
            {
                if (itemSprites[i] == null) continue;
                Color sc = itemSprites[i].color;
                sc.a = itemAlpha[i] * lit;
                itemSprites[i].color = sc;
            }
        }

        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed + phase) * pulseAmount;
        Color c = glowColor;
        c.a = intensity * pulse;
        if (hideUntilLit && DarknessOverlay.Instance != null)
            c.a *= DarknessOverlay.Instance.LightAt(transform.position + offset); // 0 in the dark, 1 inside the light
        glow.color = c;

        // Sized against the scale at spawn, so the halo follows FloatingItem pulses and shrinks with a flying pearl
        float size = radius * 2f * pulse;
        glow.transform.localScale = new Vector3(size / startScale.x, size / startScale.y, 1f);
    }

    // Lets other scripts (the Dark Chaser) flash the light
    public void SetIntensity(float value) { intensity = value; }
}
