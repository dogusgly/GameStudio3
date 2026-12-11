using UnityEngine;

// Boss health now floats over the boss as bubbles (BossBubbleBar); this component just starts it.
// It stays on the Canvas so existing references (PlayerMovement.bossHealthBar) keep working.
public class BossHealthBarUI : MonoBehaviour
{
    private BossBubbleBar bubbles;

    public void Show(BossAI target)
    {
        if (bubbles != null) Destroy(bubbles.gameObject);
        if (target == null) return;
        bubbles = BossBubbleBar.Create(target);
    }
}
