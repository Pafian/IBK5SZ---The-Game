using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

// A játékos mozgását, lövését, életerejét, lőszerét és a játékállapotot kezeli.
public class Player : MonoBehaviour
{
    SpriteRenderer sr;
    Rigidbody2D rb;
    private Animator anim;

    [Header("Életerő")]
    public int maxHp = 100;
    public int hp;
    public float speed = 0f;
    public Vector2 direction;
    private Vector2 dashdirection;
    private float dashTimer = 0f;
    public float dashSpeed = 8f;
    public float dashTime = 0.15f;
    public float dashCooldown = 1f;

    public float nextDashTime = 0f;

    public GameObject arrowPrefab;

    [Header("Ammo")]
    [SerializeField] private int startingAmmo = 3;
    [SerializeField] private int maxAmmo = 10;
    [SerializeField] private int initialPickupCount = 5;
    [SerializeField] private GameObject ammoPickupPrefab;
    [SerializeField] private Vector2 ammoSpawnMin = new Vector2(-6.5f, 0f);
    [SerializeField] private Vector2 ammoSpawnMax = new Vector2(18.5f, 8f);
    private int hasArrow;

    [Header("Véletlen ellenfelek")]
    [SerializeField] private int maximumEnemyCount = 4;
    [SerializeField] private float enemyRespawnDelay = 4f;
    [SerializeField] private Vector2 enemySpawnMin = new Vector2(-6.5f, 0f);
    [SerializeField] private Vector2 enemySpawnMax = new Vector2(18.5f, 8f);
    [SerializeField] private float minimumEnemySpawnDistance = 6f;
    [SerializeField] private float spawnMargin = 0.75f;
    private Enemy enemyTemplate;
    private readonly List<Enemy> spawnedEnemies = new List<Enemy>();
    private bool isDead;
    private bool isShooting;
    private float invulnerableUntil;
    private Vector3 baseScale;
    private GUIStyle ammoLabelStyle;
    private GUIStyle menuLabelStyle;
    private GUIStyle menuButtonStyle;
    private Bounds playAreaBounds;
    private bool hasPlayAreaBounds;
    private bool gameStarted;
    private bool gameOver;


    // Beállítja a játékost, a pályát, a kezdő lőszert és a kezdő ellenfélállapotot.
    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.freezeRotation = true;
        anim = GetComponent<Animator>();
        SetupPlayArea();
        if (hasPlayAreaBounds)
        {
            transform.position = playAreaBounds.center;
        }
        hp = maxHp;
        hasArrow = startingAmmo;
        baseScale = transform.localScale;
        gameStarted = false;
        gameOver = false;
        Time.timeScale = 0f;
        NormalizeAmmoTemplates();
        SpawnInitialAmmoPickups();
        StartCoroutine(GenerateEnemies());

    }

    private void SetupPlayArea()
    {
        GameObject wall = GameObject.Find("Wall");
        Collider2D[] wallColliders = wall != null ? wall.GetComponentsInChildren<Collider2D>() : null;
        if (wallColliders == null || wallColliders.Length == 0) return;

        playAreaBounds = wallColliders[0].bounds;
        for (int i = 1; i < wallColliders.Length; i++)
        {
            playAreaBounds.Encapsulate(wallColliders[i].bounds);
        }
        playAreaBounds.Expand(new Vector3(-1.5f, -1.5f, 0f));
        hasPlayAreaBounds = playAreaBounds.size.x > 0f && playAreaBounds.size.y > 0f;
    }

    private Vector2 RandomPlayAreaPosition(float margin)
    {
        if (!hasPlayAreaBounds)
        {
            return new Vector2(
                Random.Range(ammoSpawnMin.x + margin, ammoSpawnMax.x - margin),
                Random.Range(ammoSpawnMin.y + margin, ammoSpawnMax.y - margin));
        }

        return new Vector2(
            Random.Range(playAreaBounds.min.x + margin, playAreaBounds.max.x - margin),
            Random.Range(playAreaBounds.min.y + margin, playAreaBounds.max.y - margin));
    }

    private void SpawnInitialAmmoPickups()
    {
        if (ammoPickupPrefab == null) return;

        for (int i = 0; i < initialPickupCount; i++)
        {
            Vector2 spawnPosition = Vector2.zero;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                spawnPosition = RandomPlayAreaPosition(0.75f);

                if (Vector2.Distance(spawnPosition, transform.position) >= 2f)
                    break;
            }

            GameObject pickup = Instantiate(ammoPickupPrefab, spawnPosition, Quaternion.identity);
            pickup.SetActive(true);
        }
    }

    private void NormalizeAmmoTemplates()
    {
        ArrowPickUp[] scenePickups = FindObjectsByType<ArrowPickUp>(FindObjectsInactive.Include);
        foreach (ArrowPickUp scenePickup in scenePickups)
        {
            Destroy(scenePickup.gameObject);
        }
    }

    private IEnumerator GenerateEnemies()
    {
        Enemy[] existingEnemies = FindObjectsByType<Enemy>(FindObjectsInactive.Include);
        if (existingEnemies.Length == 0) yield break;

        enemyTemplate = existingEnemies[0];
        enemyTemplate.gameObject.SetActive(false);
        for (int i = 1; i < existingEnemies.Length; i++)
        {
            Destroy(existingEnemies[i].gameObject);
        }

        yield return new WaitForSeconds(0.5f);
        while (ActiveSpawnedEnemyCount() < maximumEnemyCount)
        {
            SpawnEnemy();
        }

        while (true)
        {
            yield return new WaitForSeconds(enemyRespawnDelay);
            while (ActiveSpawnedEnemyCount() < maximumEnemyCount)
            {
                SpawnEnemy();
            }
        }
    }

    private int ActiveSpawnedEnemyCount()
    {
        spawnedEnemies.RemoveAll(enemy => enemy == null || !enemy.gameObject.activeInHierarchy);
        return spawnedEnemies.Count;
    }

    private void SpawnEnemy()
    {
        if (enemyTemplate == null) return;

        Vector2 spawnPosition = Vector2.zero;
        bool validPosition = false;
        for (int attempt = 0; attempt < 100; attempt++)
        {
            spawnPosition = RandomPlayAreaPosition(spawnMargin);

            bool farEnoughFromPlayer = Vector2.Distance(spawnPosition, transform.position) >= minimumEnemySpawnDistance;
            bool farEnoughFromOtherEnemies = true;
            foreach (Enemy otherEnemy in spawnedEnemies)
            {
                if (otherEnemy != null && Vector2.Distance(spawnPosition, otherEnemy.transform.position) < 1.5f)
                {
                    farEnoughFromOtherEnemies = false;
                    break;
                }
            }

            if (farEnoughFromPlayer && farEnoughFromOtherEnemies)
            {
                validPosition = true;
                break;
            }
        }
        if (!validPosition) return;

        Enemy spawnedEnemy = Instantiate(enemyTemplate, spawnPosition, Quaternion.identity);
        spawnedEnemy.name = "Enemy (Random)";
        spawnedEnemy.gameObject.SetActive(true);
        spawnedEnemies.Add(spawnedEnemy);
    }

    // Minden képkockában frissíti a mozgást és a dash állapotát.
    void Update()
    {
        if (isDead) return;

        PlayerMovement();

        Vector2 mozgas = direction * speed;

        if (dashTimer > 0)
        {
            mozgas = dashdirection * dashSpeed;
            dashTimer -= Time.deltaTime;
        }

        if (rb != null)
        {
            rb.freezeRotation = true;
            rb.angularVelocity = 0f;
            rb.rotation = 0f;
            rb.linearVelocity = mozgas;
        }
        else
        {
            transform.position += (Vector3)mozgas * Time.deltaTime;
        }
    }

    void PlayerMovement()
    {
        float h = 0f;
        float v = 0f;

        if (Keyboard.current != null && Keyboard.current.dKey.isPressed)
        {
            h = 1f;
            sr.flipX = false;
        }
        if (Keyboard.current != null && Keyboard.current.aKey.isPressed)
        {
            h = -1f;
            sr.flipX = true;
        }

        if (Keyboard.current != null && Keyboard.current.wKey.isPressed)
        {
            v = 1f;
        }

        if (Keyboard.current != null && Keyboard.current.sKey.isPressed)
        {
            v = -1f;
        }

        if (h != 0f || v != 0f)
        {
            if (anim != null) anim.SetFloat("Speed", isShooting ? 0f : 1f);
            speed = 2f;
            direction = new Vector2(h, v).normalized;
        }
        else
        {
            if (anim != null) anim.SetFloat("Speed", 0f);
            speed = 0f;
            direction = Vector2.zero;
        }

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && direction != Vector2.zero && Time.time >= nextDashTime)
        {
            dashdirection = direction;
            dashTimer = dashTime;
            nextDashTime = Time.time + dashCooldown;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && hasArrow > 0 && !isShooting)
        {
            Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            Shoot(mouse - (Vector2)transform.position);
        }
    }

    private void Shoot(Vector2 targetDirection)
    {
        if (arrowPrefab == null || targetDirection == Vector2.zero || isShooting) return;

        isShooting = true;

        Vector2 shotDirection = targetDirection.normalized;
        Vector2 spawnPosition = (Vector2)transform.position + shotDirection * 0.65f;
        GameObject arrow = Instantiate(arrowPrefab, spawnPosition, Quaternion.identity);
        Arrow projectile = arrow.GetComponent<Arrow>();
        if (projectile != null)
        {
            projectile.Launch(targetDirection, fromPlayer: true);
            hasArrow--;
            StartCoroutine(ShootAnimation());
        }
        else
        {
            Destroy(arrow);
            isShooting = false;
        }
    }

    private IEnumerator ShootAnimation()
    {
        if (anim != null) anim.Play("Player_shot", 0, 0f);
        Vector3 recoilScale = new Vector3(baseScale.x * 1.08f, baseScale.y * 0.92f, baseScale.z);
        transform.localScale = recoilScale;
        yield return new WaitForSeconds(0.85f);
        if (!isDead)
        {
            transform.localScale = baseScale;
        }

        isShooting = false;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out ArrowPickUp arrowPick))
        {
            if (hasArrow < maxAmmo)
            {
                hasArrow = maxAmmo;
                arrowPick.RespawnArrow();
                Destroy(collision.gameObject);
            }
        }
    }

    private void OnGUI()
    {
        if (ammoLabelStyle == null)
        {
            ammoLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            ammoLabelStyle.normal.textColor = Color.white;
        }

        if (gameStarted && !gameOver)
        {
            GUI.Label(new Rect(20f, 20f, 220f, 40f), $"Arrow: {hasArrow}/{maxAmmo}", ammoLabelStyle);
        }

        if (!gameStarted)
        {
            DrawMenu("Játék indítása", "Játék indítása", StartGame);
        }
        else if (gameOver)
        {
            DrawMenu("Game Over", "Új játék", RestartGame);
        }
    }

    private void DrawMenu(string title, string buttonText, UnityEngine.Events.UnityAction action)
    {
        if (menuLabelStyle == null)
        {
            menuLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            menuLabelStyle.normal.textColor = Color.white;
            menuButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };
        }

        float width = 360f;
        float height = 70f;
        float x = (Screen.width - width) * 0.5f;
        float y = Screen.height * 0.35f;
        GUI.Label(new Rect(x, y, width, 70f), title, menuLabelStyle);
        if (GUI.Button(new Rect(x, y + 90f, width, height), buttonText, menuButtonStyle))
        {
            action.Invoke();
        }
    }

    private void StartGame()
    {
        gameStarted = true;
        Time.timeScale = 1f;
    }

    private void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    IEnumerator WaitForDamageAnimation()
    {
        if (anim != null) anim.SetBool("DamageTaken", true);
        yield return new WaitForSeconds(0.5f);
        if (anim != null) anim.SetBool("DamageTaken", false);
    }

    public void TakeDamage(int damage)
    {
        if (isDead || Time.time < invulnerableUntil) return;

        invulnerableUntil = Time.time + 0.65f;
        hp -= damage;
        StartCoroutine(WaitForDamageAnimation());
        Debug.Log("Találat! Maradék HP: " + hp);

        if (hp <= 0)
        {
            StartCoroutine(DeathAnimation());
        }
    }

    private IEnumerator DeathAnimation()
    {
        isDead = true;
        if (anim != null) anim.enabled = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        float elapsed = 0f;
        Color originalColor = sr != null ? sr.color : Color.white;
        while (elapsed < 0.8f)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / 0.8f);
            transform.localScale = Vector3.Lerp(baseScale, Vector3.zero, progress);
            if (sr != null)
            {
                Color color = originalColor;
                color.a = 1f - progress;
                sr.color = color;
            }
            yield return null;
        }

        gameOver = true;
        Time.timeScale = 0f;
    }
}
