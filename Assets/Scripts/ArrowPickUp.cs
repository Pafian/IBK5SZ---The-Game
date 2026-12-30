using UnityEngine;

// A felvehetõ nyílcsomag új példányát a játéktér egy véletlen pontján hozza létre.
public class ArrowPickUp : MonoBehaviour
{
    public GameObject arrowPrefab;
    public int ammoAmount = 10;
    public float respawnDelay = 1f;
    private Vector2 minimumPosition = new Vector2(-6.5f, 0f);
    private Vector2 maximumPosition = new Vector2(18.5f, 8f);
    // Új felvehetõ nyílcsomagot készít a falak által meghatározott játéktéren belül.
    public void RespawnArrow()
    {
        Vector2 randomPosition = Vector2.zero;
        GameObject wall = GameObject.Find("Wall");
        Collider2D[] wallColliders = wall != null ? wall.GetComponentsInChildren<Collider2D>() : null;
        if (wallColliders != null && wallColliders.Length > 0)
        {
            Bounds playAreaBounds = wallColliders[0].bounds;
            for (int i = 1; i < wallColliders.Length; i++)
            {
                playAreaBounds.Encapsulate(wallColliders[i].bounds);
            }

            playAreaBounds.Expand(new Vector3(-1.5f, -1.5f, 0f));
            randomPosition = new Vector2(
                Random.Range(playAreaBounds.min.x + 0.75f, playAreaBounds.max.x - 0.75f),
                Random.Range(playAreaBounds.min.y + 0.75f, playAreaBounds.max.y - 0.75f));
        }

        for (int attempt = 0; attempt < 30; attempt++)
        {
            if (wallColliders == null || wallColliders.Length == 0)
            {
                randomPosition = new Vector2(
                    Random.Range(minimumPosition.x + 0.75f, maximumPosition.x - 0.75f),
                    Random.Range(minimumPosition.y + 0.75f, maximumPosition.y - 0.75f));
            }

            if (Vector2.Distance(randomPosition, transform.position) >= 2f) break;
        }

        GameObject pickupPrefab = arrowPrefab != null ? arrowPrefab : gameObject;
        Instantiate(pickupPrefab, randomPosition, Quaternion.identity);
    }
}
