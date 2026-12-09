using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] PlayerStats stats;
    [SerializeField] float fallDeathY = -6f;
    [SerializeField] Image[] heartImages;

    public bool IsDead { get; private set; }

    int hearts;
    float invincibleUntil;
    float safeTimer;
    Vector3 safePosition;
    Rigidbody2D rb;
    SpriteRenderer sr;
    PlayerController controller;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        controller = GetComponent<PlayerController>();
        hearts = stats.maxHearts;
        safePosition = transform.position;
        UpdateHearts();
    }

    void Update()
    {
        if (!IsDead && transform.position.y < fallDeathY)
            Die();

        safeTimer += Time.deltaTime;
        if (!IsDead && safeTimer >= 0.5f && controller.IsGrounded())
        {
            safeTimer = 0f;
            safePosition = transform.position;
        }
    }

    public void Revive()
    {
        if (!IsDead) return;
        IsDead = false;
        hearts = 1;
        UpdateHearts();
        transform.position = safePosition + Vector3.up * 0.5f;
        rb.linearVelocity = Vector2.zero;
        sr.color = Color.white;
        controller.enabled = true;
        controller.InputLocked = false;
        invincibleUntil = Time.time + 2f;
        StartCoroutine(HurtRoutine());
    }

    public void TakeDamage(int damage, Vector2 fromPosition)
    {
        if (IsDead || Time.time < invincibleUntil) return;

        hearts = Mathf.Max(0, hearts - damage);
        UpdateHearts();
        if (hearts == 0) { Die(); return; }
        Sfx.Play(Sound.HitPlayer);
        Juice.Hit(transform.position);
        Juice.Flash(sr);
        Juice.Shake(0.25f, 0.25f);
        Juice.HitStop(0.08f);

        invincibleUntil = Time.time + stats.invincibleTime;
        float dir = Mathf.Sign(transform.position.x - fromPosition.x);
        if (dir == 0f) dir = 1f;
        rb.linearVelocity = new Vector2(dir * stats.knockback.x, stats.knockback.y);
        StartCoroutine(HurtRoutine());
    }

    IEnumerator HurtRoutine()
    {
        controller.InputLocked = true;
        yield return new WaitForSeconds(stats.knockbackLockTime);
        controller.InputLocked = false;

        while (Time.time < invincibleUntil)
        {
            sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(0.08f);
        }
        sr.enabled = true;
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        hearts = Mathf.Min(stats.maxHearts, hearts + amount);
        UpdateHearts();
    }

    public void Kill()
    {
        Die();
    }

    void Die()
    {
        if (IsDead) return;
        IsDead = true;
        hearts = 0;
        UpdateHearts();
        controller.enabled = false;
        rb.linearVelocity = Vector2.zero;
        sr.enabled = true;
        sr.color = Color.gray;
        Sfx.Play(Sound.DeathPlayer);
        Juice.Death(transform.position, false);
        Juice.Shake(0.35f, 0.35f);
        if (GameSession.Instance != null) GameSession.Instance.PlayerDied();
    }

    void UpdateHearts()
    {
        if (heartImages == null) return;
        for (int i = 0; i < heartImages.Length; i++)
            if (heartImages[i] != null) heartImages[i].enabled = i < hearts;
    }
}
