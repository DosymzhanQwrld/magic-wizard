using System;                                                            // для Action (события)
using Random = UnityEngine.Random;                                       // Random = случайные числа Unity (а не System)
using System.Collections;                                                // для корутин
using UnityEngine;                                                       // подключаем Unity

public class EnemyHealth : MonoBehaviour                                 ///// ОБЩЕЕ здоровье для всех врагов
{
    [SerializeField] float blinkTime = 0.15f;                            // сколько длится мигание, если нет шейдера
    [SerializeField] bool destroyOnDeath = true;                         ///// удалять врага при смерти? У босса false (ему нужна анимация смерти)
    [SerializeField, Range(0f, 1f)] float heartDropChance = 0.5f;        ///// шанс выпадения сердца: 0.5 = 50%

    public bool IsDead { get; private set; }                             // мёртв?
    public int Max { get; private set; }                                 // максимум HP
    public float Fraction => Max > 0 ? (float)health / Max : 0f;         ///// доля HP от 0 до 1 (для полоски босса и второй фазы)
    public float SoundPitch { get; set; } = 1f;                          // высота звука (у босса ниже)

    public event Action Damaged;                                         ///// СОБЫТИЕ "меня ранили" — на него подписывается босс
    public event Action Died;                                            ///// СОБЫТИЕ "я умер"

    int health;                                                          // сколько HP сейчас
    int scoreValue;                                                      // сколько очков за убийство
    SpriteRenderer sr;                                                   // картинка

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();                             // находим картинку
    }

    public void Setup(int maxHealth, int score)                          ///// враг передаёт сюда числа из своих stats
    {
        Max = maxHealth;
        health = maxHealth;                                              // начинаем с полным HP
        scoreValue = score;
    }

    public void TakeDamage(int damage)                                   ///// вызывает фаербол игрока при попадании
    {
        if (IsDead) return;                                              // уже мёртв -> ничего
        health = Mathf.Max(0, health - damage);                          ///// отнимаем урон; Max(0, ...) не даёт уйти ниже нуля
        Damaged?.Invoke();                                               ///// сообщаем подписчикам "ранен" (?. = только если кто-то подписан)
        if (health == 0)                                                 ///// HP закончилось -> СМЕРТЬ
        {
            IsDead = true;
            if (GameSession.Instance != null) GameSession.Instance.AddScore(scoreValue);   ///// даём очки
            Sfx.Play(Sound.DeathEnemy, SoundPitch);                      // звук смерти
            Juice.Death(transform.position, !destroyOnDeath);            // частицы смерти (у босса большие)
            Juice.HitStop(destroyOnDeath ? 0.06f : 0.15f);               // короткая заморозка игры (у босса дольше)
            Juice.Shake(destroyOnDeath ? 0.12f : 0.5f, destroyOnDeath ? 0.15f : 0.6f);   // тряска камеры (у босса сильнее)
            Died?.Invoke();                                              ///// сообщаем "умер" (босс запустит анимацию и победу)
            if (destroyOnDeath)                                          // обычный враг:
            {
                if (Random.value < heartDropChance) HeartPickup.Spawn(transform.position);   ///// Random.value = 0..1; меньше 0.5 -> роняем сердце
                Destroy(gameObject);                                     ///// удаляем врага со сцены
            }
            return;                                                      // дальше не идём
        }
        Sfx.Play(Sound.HitEnemy, SoundPitch);                            // ранен, но жив: звук удара
        Juice.Hit(transform.position);                                   // частицы попадания
        Juice.HitStop(0.04f);                                            // микро-заморозка 0.04 с
        if (Juice.CanFlash) Juice.Flash(sr);                             ///// есть шейдер HitFlash -> белая вспышка
        else StartCoroutine(Blink());                                    // нет -> просто мигаем
    }

    IEnumerator Blink()                                                  // корутина мигания
    {
        if (sr == null) yield break;                                     // нет картинки -> выходим
        sr.enabled = false;                                              // спрятали
        yield return new WaitForSeconds(blinkTime);                      // подождали 0.15 с
        sr.enabled = true;                                               // показали
    }
}
