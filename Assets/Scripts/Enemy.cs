using UnityEngine;

// Az ellenfél mozgását, támadását, sebződését és halálát kezeli.
public class Enemy : MonoBehaviour
{
    public float speed = 1.2f;
    private Player player;
    private Animator anim;
    private SpriteRenderer spriteRenderer;
    private SheetAnimator sheetAnimator;
    private Vector3 baseScale;
    private bool isDying;
    public float hitInterval = 1.5f;
    private float hitTimer;

    public int maxHp = 30;
    private int hp;
    public int damage = 10;
    public float attackRange = 1.2f;
    public float detectionRange = 12f;
    public float maximumSpeed = 1.5f;

    // Beállítja az ellenfél kezdeti állapotát és betölti a hozzá tartozó animációkat.
    void Start()
    {
        hitTimer = hitInterval;
        player = FindAnyObjectByType<Player>();
        speed = Mathf.Min(speed, maximumSpeed);
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (player != null)
        {
            transform.localScale = player.transform.localScale;
        }
        sheetAnimator = gameObject.AddComponent<SheetAnimator>();
        sheetAnimator.Configure("Animation/Enemy", "Attack_1", "Dead");
        hp = maxHp;
        baseScale = transform.localScale;
    }

    // Minden képkockában frissíti az ellenfél viselkedését.
    void Update()
    {
        if (isDying) return;
        EnemyMovement();
    }

    void EnemyMovement()
    {
        if (player == null) return;

        hitTimer -= Time.deltaTime;
        float distance = Vector2.Distance(transform.position, player.transform.position);

        // A játékos követése a megadott érzékelési tartományon belül.
        if (distance < detectionRange && distance > 0.8f)
        {
            transform.position = Vector2.MoveTowards(transform.position, player.transform.position, speed * Time.deltaTime);
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = player.transform.position.x < transform.position.x;
            }
        }

        if (anim != null) anim.SetFloat("Speed", distance < detectionRange && distance > 0.8f ? 1f : 0f);
        if (anim == null)
        {
            float bounce = 1f + Mathf.Sin(Time.time * 8f) * 0.035f;
            transform.localScale = new Vector3(baseScale.x, baseScale.y * bounce, baseScale.z);
        }

        // Támadás, ha az ellenfél elég közel van és letelt a támadási időköz.
        if (distance <= attackRange && hitTimer <= 0f)
        {
            player.TakeDamage(damage);
            if (sheetAnimator != null) sheetAnimator.PlayAttack();
            hitTimer = hitInterval;
        }
    }

    public void TakeDamage(int amount)
    {
        if (hp <= 0) return;

        hp -= amount;
        if (anim != null) anim.SetTrigger("Hurt");
        if (hp <= 0 && !isDying)
        {
            StartCoroutine(DeathAnimation());
        }
    }

    private System.Collections.IEnumerator DeathAnimation()
    {
        isDying = true;
        if (anim != null) anim.SetTrigger("Dead");
        if (sheetAnimator != null) sheetAnimator.PlayDeath();

        Color originalColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
        float elapsed = 0f;
        while (elapsed < 0.45f)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / 0.45f);
            transform.localScale = Vector3.Lerp(baseScale, Vector3.zero, progress);
            if (spriteRenderer != null)
            {
                Color color = originalColor;
                color.a = 1f - progress;
                spriteRenderer.color = color;
            }
            yield return null;
        }

        Destroy(gameObject);
    }

}
