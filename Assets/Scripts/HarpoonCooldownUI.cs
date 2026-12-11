using UnityEngine;
using UnityEngine.UI;

// Bottom-left harpoon cooldown: a small spear icon and a bar that fills left to right while the
// harpoon recharges. The bar turns cyan and pops when the harpoon is ready. No numbers.
// Builds itself under the Canvas (PlayerMovement calls Create in Start), so it works in every level
// without editing the scenes.
public class HarpoonCooldownUI : MonoBehaviour
{
    public PlayerMovement player;
    public Vector2 margin = new Vector2(36f, 36f);
    public float barWidth = 190f;
    public float barHeight = 18f;

    static readonly Color ReadyColor = new Color(0.25f, 0.95f, 1f, 1f);
    static readonly Color EmptyColor = new Color(1f, 0.5f, 0.15f, 1f);
    static readonly Color BackColor = new Color(0.03f, 0.07f, 0.12f, 0.88f);

    private RectTransform rect, fillRect;
    private Image fill;
    private Image[] spear;
    private bool wasReady = true;
    private float popTimer;
    private const float PopTime = 0.3f;

    public static HarpoonCooldownUI Create(PlayerMovement owner)
    {
        HarpoonCooldownUI existing = FindFirstObjectByType<HarpoonCooldownUI>();
        if (existing != null) { existing.player = owner; return existing; }

        Canvas canvas = owner.oxygenSlider != null ? owner.oxygenSlider.GetComponentInParent<Canvas>() : null;
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return null;
        canvas = canvas.rootCanvas;

        GameObject go = new GameObject("HarpoonCooldown", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        go.transform.SetAsFirstSibling(); // Behind menus and banners
        HarpoonCooldownUI ui = go.AddComponent<HarpoonCooldownUI>();
        ui.player = owner;
        return ui;
    }

    void Start()
    {
        float iconSize = barHeight * 1.9f;
        float gap = 8f;

        rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = margin;
        rect.sizeDelta = new Vector2(iconSize + gap + barWidth, iconSize);

        // Spear icon on the left, tilted 45 degrees
        RectTransform icon = NewRect("Spear", rect);
        SetRect(icon, new Vector2(iconSize * 0.5f, iconSize * 0.5f), Vector2.zero, Vector2.zero);
        icon.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image shaft = MakeImage("Shaft", icon, Color.white);
        SetRect(shaft.rectTransform, Vector2.zero, new Vector2(iconSize * 0.07f, iconSize * 0.78f), new Vector2(0.5f, 0.5f));
        Image tip = MakeImage("Tip", icon, Color.white);
        SetRect(tip.rectTransform, new Vector2(0f, iconSize * 0.39f), new Vector2(iconSize * 0.2f, iconSize * 0.2f), new Vector2(0.5f, 0.5f));
        tip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image tail = MakeImage("Tail", icon, Color.white);
        SetRect(tail.rectTransform, new Vector2(0f, -iconSize * 0.34f), new Vector2(iconSize * 0.3f, iconSize * 0.06f), new Vector2(0.5f, 0.5f));
        spear = new[] { shaft, tip, tail };

        // Bar: dark frame, dark background, fill grows from the left
        RectTransform bar = NewRect("Bar", rect);
        bar.anchorMin = bar.anchorMax = new Vector2(0f, 0.5f);
        bar.pivot = new Vector2(0f, 0.5f);
        bar.anchoredPosition = new Vector2(iconSize + gap, 0f);
        bar.sizeDelta = new Vector2(barWidth, barHeight);

        Image frame = MakeImage("Frame", bar, new Color(0f, 0f, 0f, 0.6f));
        frame.rectTransform.anchorMin = Vector2.zero;
        frame.rectTransform.anchorMax = Vector2.one;
        frame.rectTransform.offsetMin = new Vector2(-3f, -3f);
        frame.rectTransform.offsetMax = new Vector2(3f, 3f);

        Image back = MakeImage("Back", bar, BackColor);
        Stretch(back.rectTransform);

        fill = MakeImage("Fill", bar, ReadyColor);
        fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Refresh(1f);
    }

    void Update()
    {
        if (player == null || rect == null) return;

        float charge = player.HarpoonCharge;
        bool ready = charge >= 0.999f;
        if (ready && !wasReady) popTimer = PopTime;
        wasReady = ready;

        Refresh(charge);

        if (popTimer > 0f)
        {
            popTimer -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(popTimer / PopTime);
            rect.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, k * k);
            fill.color = Color.Lerp(ReadyColor, Color.white, k);
        }
        else rect.localScale = Vector3.one;
    }

    void Refresh(float charge)
    {
        bool ready = charge >= 0.999f;
        fillRect.anchorMax = new Vector2(Mathf.Clamp01(charge), 1f);
        if (popTimer <= 0f) fill.color = ready ? ReadyColor : Color.Lerp(EmptyColor, ReadyColor, charge * charge);

        Color iconColor = ready ? ReadyColor : new Color(0.55f, 0.62f, 0.7f, 1f);
        foreach (Image s in spear) s.color = iconColor;
    }

    // ---------- helpers ----------
    static RectTransform NewRect(string name, RectTransform parent)
    {
        RectTransform t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(parent, false);
        return t;
    }

    static Image MakeImage(string name, RectTransform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static void Stretch(RectTransform t)
    {
        t.anchorMin = Vector2.zero;
        t.anchorMax = Vector2.one;
        t.offsetMin = t.offsetMax = Vector2.zero;
    }

    static void SetRect(RectTransform t, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        t.anchorMin = t.anchorMax = new Vector2(pivot == Vector2.zero ? 0f : 0.5f, pivot == Vector2.zero ? 0f : 0.5f);
        t.pivot = pivot == Vector2.zero ? new Vector2(0.5f, 0.5f) : pivot;
        t.anchoredPosition = pos;
        t.sizeDelta = size;
    }
}
