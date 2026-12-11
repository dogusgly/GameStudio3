using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Harpoon : MonoBehaviour
{
    public float speed = 15f;
    public float lifeTime = 3f;
    public Vector3 direction = Vector3.up;
    public GameObject hitEffectPrefab; // Optional: explosion / bubble burst particle
    private Rigidbody body;
    private BossAI target;
    private GameObject enemyTarget;
    private Collider enemyCollider;
    private bool spent;

    // Enemies named "Jellyfish..." (the "Jellyfish(Clone)" objects) can't be hit or auto-targeted:
    // the harpoon flies straight through them.
    public const string ImmuneNamePrefix = "Jellyfish";

    public static bool IsImmune(GameObject go)
    {
        for (Transform t = go != null ? go.transform : null; t != null; t = t.parent)
            if (t.name.StartsWith(ImmuneNamePrefix)) return true;
        return false;
    }

    // Nearest on-screen "Enemy" the harpoon may lock onto (jellyfish excluded); null if none
    public static GameObject FindEnemyTarget(Vector3 from, float maxDistance)
    {
        Camera cam = Camera.main;
        GameObject best = null;
        float bestSqr = maxDistance * maxDistance;
        foreach (GameObject e in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            if (!e.activeInHierarchy || IsImmune(e)) continue;

            // An anglerfish still hiding in the dark can't be locked onto (it would give the surprise away)
            DarkChaser hidden = e.GetComponentInParent<DarkChaser>();
            if (hidden != null && !hidden.IsRevealed) continue;

            Vector3 p = AimPointOf(e);
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(p);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue; // Off-screen: can't be aimed at
            }

            Vector3 d = p - from;
            d.z = 0f;
            float sqr = d.sqrMagnitude;
            if (sqr < bestSqr) { bestSqr = sqr; best = e; }
        }
        return best;
    }

    public static Vector3 AimPointOf(GameObject enemy)
    {
        Collider c = enemy.GetComponentInChildren<Collider>();
        return c != null ? c.bounds.center : enemy.transform.position;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        Destroy(gameObject, lifeTime);
    }

    public void Launch(Vector3 aim, BossAI boss, GameObject enemy = null)
    {
        direction = aim;
        target = boss;
        enemyTarget = boss == null ? enemy : null;
        enemyCollider = enemyTarget != null ? enemyTarget.GetComponentInChildren<Collider>() : null;
    }

    void FixedUpdate()
    {
        if (spent) return;

        Vector3 position = body.position;
        position.z = 0f;
        float step = speed * Time.fixedDeltaTime;

        bool homing = false;
        Vector3 aimPoint = Vector3.zero;
        if (target != null && target.IsTargetable)
        {
            homing = true;
            aimPoint = target.AimPoint;
        }
        else if (enemyTarget != null && enemyTarget.CompareTag("Enemy")) // Tag is removed when an enemy starts leaving/dying
        {
            homing = true;
            aimPoint = enemyCollider != null ? enemyCollider.bounds.center : enemyTarget.transform.position;
        }

        if (homing)
        {
            Vector3 toTarget = aimPoint - position;
            toTarget.z = 0f;
            float distance = toTarget.magnitude;
            if (distance > 0.0001f)
            {
                direction = toTarget / distance;
                float angle = Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg;
                body.MoveRotation(Quaternion.Euler(0f, 0f, angle));
            }
            step = Mathf.Min(step, distance);
        }

        body.MovePosition(position + direction * step);
    }

    void OnTriggerEnter(Collider other)
    {
        if (spent) return;

        if (other.CompareTag("Enemy"))
        {
            GameObject enemy = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            if (IsImmune(enemy) || IsImmune(other.gameObject)) return; // Jellyfish: harpoon passes through

            spent = true;

            // Pufferfish bursts with its own animation and blast
            PufferEnemy puffer = enemy.GetComponentInParent<PufferEnemy>();
            if (puffer != null)
            {
                puffer.Burst();
                Destroy(gameObject);
                return;
            }

            // Anglerfish takes two hits
            DarkChaser anglerfish = enemy.GetComponentInParent<DarkChaser>();
            if (anglerfish != null)
            {
                anglerfish.TakeHarpoonHit(hitEffectPrefab);
                Destroy(gameObject);
                return;
            }

            if (hitEffectPrefab != null) Instantiate(hitEffectPrefab, enemy.transform.position, Quaternion.identity);
            AudioManager.PlaySfx(Sfx.EnemyExplode);
            Destroy(enemy);
            Destroy(gameObject);
        }
        else if (other.CompareTag("Boss"))
        {
            spent = true;
            BossAI boss = other.GetComponentInParent<BossAI>();
            if (boss != null) boss.TakeHarpoonHit();
            Destroy(gameObject);
        }
    }
}
