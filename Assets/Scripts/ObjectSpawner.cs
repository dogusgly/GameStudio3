using System.Collections.Generic;
using UnityEngine;

public class ObjectSpawner : MonoBehaviour
{
    public GameObject oxygenPrefab;
    public GameObject enemyPrefab;
    public GameObject pearlPrefab; // Added pearl prefab

    public float oxygenSpawnInterval = 3f;
    public float enemySpawnInterval = 5f;
    public float pearlSpawnInterval = 4f; // Pearls spawn every 4 seconds

    public float minX = -8f;
    public float maxX = 8f;

    private float oxygenTimer = 0f;
    private float enemyTimer = 0f;
    private float pearlTimer = 0f;

    public GameObject extraEnemyPrefab;
    public float extraEnemySpawnInterval = 7f;
    public float extraEnemyFirstDelay = 4f; // Breathing room at the start of the level
    private float extraEnemyTimer;
    [SerializeField] private bool clearEnemiesOnBossFight;
    private readonly List<GameObject> spawnedEnemies = new();

    void Start()
    {
        extraEnemyTimer = extraEnemyFirstDelay;
    }

    public CameraScroll mainCameraScript;

    // Stop spawning when boss is triggered
    public bool isSpawningActive = true;

    void Update()
    {
        if (mainCameraScript != null && mainCameraScript.isDiving && isSpawningActive)
        {
            // 1. Oxygen
            oxygenTimer -= Time.deltaTime;
            if (oxygenTimer <= 0f)
            {
                SpawnObject(oxygenPrefab);
                oxygenTimer = oxygenSpawnInterval;
            }

            // 2. Enemy
            if (enemyPrefab != null)
            {
                enemyTimer -= Time.deltaTime;
                if (enemyTimer <= 0f)
                {
                    SpawnEnemy(enemyPrefab);
                    enemyTimer = enemySpawnInterval;
                }
            }

            // 2b. Level-specific extra enemy (Level 2: Dark Chaser). Leave empty in Level 1.
            if (extraEnemyPrefab != null)
            {
                extraEnemyTimer -= Time.deltaTime;
                if (extraEnemyTimer <= 0f)
                {
                    SpawnEnemy(extraEnemyPrefab);
                    extraEnemyTimer = extraEnemySpawnInterval;
                }
            }

            // 3. Pearl
            if (pearlPrefab != null)
            {
                pearlTimer -= Time.deltaTime;
                if (pearlTimer <= 0f)
                {
                    SpawnObject(pearlPrefab);
                    pearlTimer = pearlSpawnInterval;
                }
            }
        }
    }

    public void StopForBossFight()
    {
        isSpawningActive = false;
        foreach (GameObject enemy in spawnedEnemies)
        {
            if (enemy == null) continue;
            enemy.SetActive(false);
            Destroy(enemy);
        }
        spawnedEnemies.Clear();
    }

    void SpawnEnemy(GameObject prefab)
    {
        GameObject enemy = SpawnObject(prefab);
        if (!clearEnemiesOnBossFight) return;

        spawnedEnemies.RemoveAll(spawned => spawned == null);
        spawnedEnemies.Add(enemy);
    }

    GameObject SpawnObject(GameObject prefabToSpawn)
    {
        // Keep clear of the reef rocks along the sides (ReefSpawner knows how far in they reach)
        float limit = ReefSpawner.ItemHalfWidthAt(transform.position.y);
        float lo = Mathf.Max(minX, -limit), hi = Mathf.Min(maxX, limit);

        // Don't spawn on top of an enemy or another pickup (e.g. a tank inside a jellyfish): try a few spots
        Vector3 spawnPosition = Vector3.zero;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            spawnPosition = new Vector3(Random.Range(lo, hi), transform.position.y, 0f);
            if (!OverlapsSpawnable(spawnPosition)) break;
        }
        return Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity);
    }

    const float SpawnClearRadius = 1.4f;

    static bool OverlapsSpawnable(Vector3 position)
    {
        foreach (Collider c in Physics.OverlapSphere(position, SpawnClearRadius, ~0, QueryTriggerInteraction.Collide))
        {
            if (c.CompareTag("Enemy") || c.CompareTag("Oxygen") || c.CompareTag("Pearl") || c.CompareTag("Boss"))
                return true;
        }
        return false;
    }
}
