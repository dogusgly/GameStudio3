using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5.0f;
    public float dashSpeed = 15.0f;
    public float dashDuration = 0.2f;

    public CameraScroll mainCameraScript;
    public ObjectSpawner spawnerScript;

    public float screenMinX = -8.5f;
    public float screenMaxX = 8.5f;

    public SpriteRenderer spriteRend;

    // Harpoon Settings
    public GameObject harpoonPrefab;
    public float harpoonCooldown = 1.0f;
    private float nextHarpoonTime = 0f;
    private Vector3 lastAimDirection = Vector3.up;

    public GameObject bossPrefab;

    // UI Settings
    public Slider oxygenSlider;
    public Image oxygenFillImage;
    public float maxOxygen = 100f;
    public float oxygenDrainRate = 5f;
    private float currentOxygen;

    // Low oxygen red screen flash
    public Image lowOxygenFlash;
    public float lowOxygenFlashDuration = 0.25f;
    public float lowOxygenFlashAlpha = 0.3f;
    private bool isLowOxygen = false;

    // Health Settings
    public Slider healthSlider;
    public TextMeshProUGUI healthText;
    public HealthBarUI healthBarUI;
    public float maxHealth = 100f;
    public float noOxygenDamage = 10f;
    public float noOxygenDamageInterval = 2f;
    public float enemyDamage = 15f;
    public float damageCooldown = 1f; // Prevents one enemy from hitting every frame
    private float currentHealth;
    private float nextDamageTime = 0f;
    private float noOxygenTimer = 0f;
    private Coroutine screenFlashRoutine;

    public GameOverUI gameOverUI;
    private bool isDead = false;

    // Damage feedback (screen shake + red flash)
    public float enemyHitShake = 0.25f;
    public float enemyHitFlashAlpha = 0.45f;
    public float noOxygenHitShake = 0.12f;
    public float noOxygenHitFlashAlpha = 0.3f;
    public float hitShakeDuration = 0.3f;

    // Low health warning: stronger shake and repeating red flash
    public float lowHealthThreshold = 25f;
    public float lowHealthFlashInterval = 1.5f;
    private float nextLowHealthFlashTime = 0f;

    public Slider pearlProgressBar;
    public TextMeshProUGUI bossWarningText;
    private int collectedPearls = 0;
    private bool bossSequenceStarted = false;

    private Rigidbody rb;
    private float dashTimer = 0.0f;
    private bool isDashing = false;
    private Vector3 movement;
    private bool hasJumped = false;
    private float introDropTimer = 0f;
    private Camera mainCam;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        mainCam = Camera.main;
        currentOxygen = maxOxygen;
        currentHealth = maxHealth;

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
        UpdateHealthUI();

        if (pearlProgressBar != null)
        {
            pearlProgressBar.maxValue = 10;
            pearlProgressBar.value = 0;
        }

        if (oxygenSlider != null)
        {
            oxygenSlider.maxValue = maxOxygen;
            oxygenSlider.value = currentOxygen;
        }

        if (bossWarningText != null) bossWarningText.gameObject.SetActive(false);
    }

    void Update()
    {
        if (isDead) return;

        if (!hasJumped)
        {
            if (Input.GetButtonDown("Jump"))
            {
                hasJumped = true;
                introDropTimer = 0.5f;
                if (mainCameraScript != null) mainCameraScript.isDiving = true;
            }
            return;
        }

        if (!bossSequenceStarted) currentOxygen -= oxygenDrainRate * Time.deltaTime;

        // Out of oxygen: lose a chunk of health every few seconds instead of dying instantly
        if (currentOxygen <= 0)
        {
            currentOxygen = 0;
            if (!bossSequenceStarted)
            {
                noOxygenTimer += Time.deltaTime;
                if (noOxygenTimer >= noOxygenDamageInterval)
                {
                    noOxygenTimer = 0f;
                    ApplyDamage(noOxygenDamage, noOxygenHitShake, noOxygenHitFlashAlpha);
                }
            }
        }
        else
        {
            noOxygenTimer = 0f;
        }

        if (oxygenSlider != null)
        {
            oxygenSlider.value = currentOxygen;
            if (currentOxygen < 25f)
            {
                if (oxygenFillImage != null) oxygenFillImage.color = Color.red;
                if (mainCameraScript != null) mainCameraScript.isShaking = true;

                // Flash the screen red once when oxygen first drops below the limit
                if (!isLowOxygen) ScreenFlash(lowOxygenFlashAlpha);
                isLowOxygen = true;
            }
            else
            {
                if (oxygenFillImage != null) oxygenFillImage.color = Color.cyan;
                if (mainCameraScript != null) mainCameraScript.isShaking = false;
                isLowOxygen = false;
            }
        }

        if (currentHealth < lowHealthThreshold && currentHealth > 0)
        {
            if (mainCameraScript != null) mainCameraScript.isStrongShaking = true;
            if (Time.time >= nextLowHealthFlashTime)
            {
                ScreenFlash(lowOxygenFlashAlpha);
                nextLowHealthFlashTime = Time.time + lowHealthFlashInterval;
            }
        }
        else if (mainCameraScript != null)
        {
            mainCameraScript.isStrongShaking = false;
        }

        if (currentHealth <= 0) Die();

        if (introDropTimer > 0)
        {
            introDropTimer -= Time.deltaTime;
            movement = new Vector3(0f, -1f, 0f);
            lastAimDirection = Vector3.down;
        }
        else
        {
            float moveX = Input.GetAxis("Horizontal");
            float moveY = Input.GetAxis("Vertical");
            movement = new Vector3(moveX, moveY, 0f);

            if (movement.magnitude > 0.1f)
            {
                lastAimDirection = movement.normalized;
            }

            if (spriteRend != null)
            {
                if (moveX > 0) spriteRend.flipX = false;
                else if (moveX < 0) spriteRend.flipX = true;
            }
        }

        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0) isDashing = false;
        }

        if (introDropTimer <= 0 && Input.GetButtonDown("Jump"))
        {
            if (!isDashing)
            {
                isDashing = true;
                dashTimer = dashDuration;
            }
        }

        if (introDropTimer <= 0 && Input.GetButtonDown("Fire1") && Time.time >= nextHarpoonTime)
        {
            ShootHarpoon();
            nextHarpoonTime = Time.time + harpoonCooldown;
        }
    }

    void FixedUpdate()
    {
        if (!hasJumped) return;
        if (isDashing) rb.linearVelocity = movement.normalized * dashSpeed;
        else rb.linearVelocity = movement.normalized * moveSpeed;
    }

    void LateUpdate()
    {
        Vector3 clampedPosition = transform.position;
        clampedPosition.x = Mathf.Clamp(clampedPosition.x, screenMinX, screenMaxX);
        transform.position = clampedPosition;
    }

    void ShootHarpoon()
    {
        if (harpoonPrefab != null)
        {
            Vector3 spawnPosition = transform.position + (lastAimDirection * 1.5f);
            GameObject newHarpoon = Instantiate(harpoonPrefab, spawnPosition, Quaternion.identity);

            newHarpoon.transform.up = lastAimDirection;

            Harpoon harpoonScript = newHarpoon.GetComponent<Harpoon>();
            if (harpoonScript != null)
            {
                harpoonScript.direction = lastAimDirection;
            }
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("DeathWall"))
        {
            if (!bossSequenceStarted) Die();
        }
        else if (collision.gameObject.CompareTag("Enemy"))
        {
            TakeDamage(enemyDamage);
        }
        else if (collision.gameObject.CompareTag("Boss"))
        {
            RestartLevel();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Oxygen"))
        {
            currentOxygen += 40f;
            if (currentOxygen > maxOxygen) currentOxygen = maxOxygen;
            Destroy(other.gameObject);
        }

        if (other.CompareTag("Enemy")) TakeDamage(enemyDamage);
        if (other.CompareTag("Boss")) RestartLevel();

        if (other.CompareTag("Pearl"))
        {
            // 1. Disable collision immediately so it isn't collected twice
            Collider col = other.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            // 2. Start the flying animation to the UI slider
            StartCoroutine(FlyPearlToUI(other.gameObject));
        }
    }

    // NEW: Pearl Flying Coroutine
    private IEnumerator FlyPearlToUI(GameObject pearl)
    {
        // Fallback if UI components are missing
        if (pearlProgressBar == null || mainCam == null)
        {
            CollectPearlLogic();
            Destroy(pearl);
            yield break;
        }

        Vector3 startPos = pearl.transform.position;
        Vector3 startScale = pearl.transform.localScale;
        float duration = 0.5f; // Flight time (half a second)
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            if (pearl == null) yield break;

            elapsedTime += Time.deltaTime;
            float t = elapsedTime / duration;

            // Smooth ease-in effect
            float smoothT = t * t * (3f - 2f * t);

            // Convert UI screen position to a World position
            Vector3 screenPos = pearlProgressBar.transform.position;
            screenPos.z = Mathf.Abs(mainCam.transform.position.z);
            Vector3 targetWorldPos = mainCam.ScreenToWorldPoint(screenPos);
            targetWorldPos.z = 0f;

            // Move and shrink the pearl towards the slider
            pearl.transform.position = Vector3.Lerp(startPos, targetWorldPos, smoothT);
            pearl.transform.localScale = Vector3.Lerp(startScale, startScale * 0.3f, smoothT);

            yield return null;
        }

        Destroy(pearl);
        CollectPearlLogic(); // Add to UI counter AFTER the flight is done
    }

    private void CollectPearlLogic()
    {
        collectedPearls++;
        if (pearlProgressBar != null) pearlProgressBar.value = collectedPearls;

        if (collectedPearls >= 10 && !bossSequenceStarted)
        {
            StartBossSequence();
        }
    }

    void StartBossSequence()
    {
        bossSequenceStarted = true;
        if (spawnerScript != null) spawnerScript.isSpawningActive = false;
        if (mainCameraScript != null) mainCameraScript.isDiving = false;
        StartCoroutine(BossCountdownRoutine());
    }

    private IEnumerator BossCountdownRoutine()
    {
        if (bossWarningText != null)
        {
            bossWarningText.gameObject.SetActive(true);
            bossWarningText.text = "BOSS COMING!";
            yield return new WaitForSeconds(1.5f);
            bossWarningText.text = "3";
            yield return new WaitForSeconds(1f);
            bossWarningText.text = "2";
            yield return new WaitForSeconds(1f);
            bossWarningText.text = "1";
            yield return new WaitForSeconds(1f);
            bossWarningText.text = "FIGHT!";
            yield return new WaitForSeconds(1f);
            bossWarningText.gameObject.SetActive(false);
        }

        if (bossPrefab != null && mainCam != null)
        {
            Vector3 spawnPos = new Vector3(0f, mainCam.transform.position.y + 4.5f, 0f);
            Instantiate(bossPrefab, spawnPos, Quaternion.identity);
        }
    }

    void TakeDamage(float amount)
    {
        if (Time.time < nextDamageTime) return;
        nextDamageTime = Time.time + damageCooldown;

        ApplyDamage(amount, enemyHitShake, enemyHitFlashAlpha);
    }

    // Every health loss goes through here so it always gets the same feedback
    void ApplyDamage(float amount, float shake, float flashAlpha)
    {
        currentHealth -= amount;
        UpdateHealthUI();

        if (mainCameraScript != null) mainCameraScript.HitShake(shake, hitShakeDuration);
        ScreenFlash(flashAlpha);
        nextLowHealthFlashTime = Time.time + lowHealthFlashInterval; // Don't cut the hit flash short
        if (healthBarUI != null) healthBarUI.PlayHit(shake / noOxygenHitShake);

        if (currentHealth <= 0) Die();
    }

    void ScreenFlash(float alpha)
    {
        if (lowOxygenFlash == null) return;
        if (screenFlashRoutine != null) StopCoroutine(screenFlashRoutine);
        screenFlashRoutine = StartCoroutine(ScreenFlashRoutine(alpha));
    }

    void UpdateHealthUI()
    {
        if (currentHealth < 0) currentHealth = 0;
        if (healthSlider != null) healthSlider.value = currentHealth;
        if (healthText != null) healthText.text = Mathf.CeilToInt(currentHealth).ToString();
    }

    IEnumerator ScreenFlashRoutine(float alpha)
    {
        Color c = lowOxygenFlash.color;
        float t = 0f;
        while (t < lowOxygenFlashDuration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(alpha, 0f, t / lowOxygenFlashDuration);
            lowOxygenFlash.color = c;
            yield return null;
        }
        c.a = 0f;
        lowOxygenFlash.color = c;
    }

    void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Out of health or out of bounds: show the game over screen
    void Die()
    {
        if (isDead) return;
        isDead = true;

        if (gameOverUI == null)
        {
            RestartLevel();
            return;
        }

        // Clear warning effects so they don't freeze on screen while paused
        if (screenFlashRoutine != null) StopCoroutine(screenFlashRoutine);
        if (lowOxygenFlash != null)
        {
            Color c = lowOxygenFlash.color;
            c.a = 0f;
            lowOxygenFlash.color = c;
        }
        if (mainCameraScript != null)
        {
            mainCameraScript.isShaking = false;
            mainCameraScript.isStrongShaking = false;
        }

        gameOverUI.Show();
    }
}