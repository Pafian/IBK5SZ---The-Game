using UnityEngine;

// A kilőtt nyíl mozgását és az ellenféllel vagy a játékossal való találatot kezeli.
public class Arrow : MonoBehaviour
{
    public float speed = 6f;
    public int damage = 10;
    private Vector2 direction;
    private bool fromPlayer;
    private bool hasHit;

    public void Launch(Vector2 dir, bool fromPlayer)
    {
        direction = dir.normalized;
        this.fromPlayer = fromPlayer;
        transform.right = direction;
        Destroy(gameObject, 3f);
    }

    // A nyilat előre mozgatja, és gyors mozgás esetén is ellenőrzi a köztes találatokat.
    void Update()
    {
        if (hasHit) return;

        float distance = speed * Time.deltaTime;
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, direction, distance);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.transform == transform) continue;

            if (fromPlayer)
            {
                Enemy enemy = hit.collider.GetComponentInParent<Enemy>();
                if (enemy != null)
                {
                    hasHit = true;
                    enemy.TakeDamage(damage);
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                Player player = hit.collider.GetComponentInParent<Player>();
                if (player != null)
                {
                    hasHit = true;
                    player.TakeDamage(damage);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        transform.position += (Vector3)direction * distance;
    }

    // Fizikai trigger esetén is elvégzi a találatkezelést.
    void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasHit) return;

        if (fromPlayer)
        {
            Enemy enemy = collision.GetComponentInParent<Enemy>();
            if (enemy != null)
            {
                hasHit = true;
                enemy.TakeDamage(damage);
                Destroy(gameObject);
            }
        }
        else if (!fromPlayer)
        {
            Player player = collision.GetComponentInParent<Player>();
            if (player != null)
            {
                hasHit = true;
                player.TakeDamage(damage);
                Destroy(gameObject);
            }
        }
    }
}
