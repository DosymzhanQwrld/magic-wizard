using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    [SerializeField] float lifeTime = 3f;
    [SerializeField] bool hitsPlayer;
    [SerializeField] LayerMask groundMask;

    static readonly Dictionary<Projectile, Stack<Projectile>> pools = new Dictionary<Projectile, Stack<Projectile>>();

    Rigidbody2D rb;
    int damage;
    float dieAt;
    bool flying;
    Projectile prefab;

    public static Projectile Spawn(Projectile prefab, Vector3 position)
    {
        if (!pools.TryGetValue(prefab, out Stack<Projectile> pool))
        {
            pool = new Stack<Projectile>();
            pools[prefab] = pool;
        }

        while (pool.Count > 0)
        {
            Projectile reused = pool.Pop();
            if (reused == null) continue;
            reused.transform.position = position;
            reused.gameObject.SetActive(true);
            return reused;
        }

        Projectile created = Instantiate(prefab, position, Quaternion.identity);
        created.prefab = prefab;
        return created;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
    }

    public void Launch(Vector2 direction, float speed, int hitDamage)
    {
        damage = hitDamage;
        Vector2 dir = direction.normalized;
        rb.linearVelocity = dir * speed;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        dieAt = Time.time + lifeTime;
        flying = true;
    }

    void Update()
    {
        if (flying && Time.time >= dieAt) Release();
    }

    void Release()
    {
        if (!flying) return;
        flying = false;
        rb.linearVelocity = Vector2.zero;
        if (prefab == null) { Destroy(gameObject); return; }
        gameObject.SetActive(false);
        pools[prefab].Push(this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!flying) return;

        if ((groundMask.value & (1 << other.gameObject.layer)) != 0)
        {
            Release();
            return;
        }

        if (hitsPlayer)
        {
            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player != null)
            {
                player.TakeDamage(damage, transform.position);
                Release();
            }
        }
        else
        {
            EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                Release();
            }
        }
    }
}
