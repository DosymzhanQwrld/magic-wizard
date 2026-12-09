using System.Collections.Generic;
using UnityEngine;

public class HeartPickup : MonoBehaviour
{
    const float Size = 0.6f;

    [SerializeField] int heal = 1;
    [SerializeField] float bobHeight = 0.12f;
    [SerializeField] float bobSpeed = 3f;
    [SerializeField] float lifeTime = 12f;

    static readonly Stack<HeartPickup> pool = new Stack<HeartPickup>();
    static Sprite sprite;

    Vector3 start;
    float dieAt;

    public static void Spawn(Vector3 position)
    {
        HeartPickup heart = null;
        while (pool.Count > 0 && heart == null) heart = pool.Pop();
        if (heart == null) heart = Create();

        heart.start = position + Vector3.up * 0.3f;
        heart.transform.position = heart.start;
        heart.dieAt = Time.time + heart.lifeTime;
        heart.gameObject.SetActive(true);
    }

    static HeartPickup Create()
    {
        if (sprite == null) sprite = Resources.Load<Sprite>("Heart");

        GameObject go = new GameObject("Heart Pickup");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 10;
        if (sprite != null) go.transform.localScale = Vector3.one * (Size / sprite.bounds.size.x);

        CircleCollider2D trigger = go.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;

        return go.AddComponent<HeartPickup>();
    }

    void Update()
    {
        transform.position = start + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        if (Time.time >= dieAt) Release();
    }

    void Release()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        pool.Push(this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || player.IsDead) return;
        player.Heal(heal);
        Sfx.Play(Sound.Pickup);
        Juice.Pickup(transform.position);
        Release();
    }
}
