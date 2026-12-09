using TMPro;                                                             // для текста над врагом
using UnityEngine;                                                       // подключаем Unity

public class FlyingEyeEnemy : MonoBehaviour                              ///// летающий глаз: нет физики и нет EnemyVision, двигаем позицию напрямую
{
    enum State { Hover, WindUp, Dive, Return }                           ///// МАШИНА СОСТОЯНИЙ: парит, замах, пике, возврат

    [Header("Attack")]
    [SerializeField] FlyingEyeStats stats;                               ///// числа из ассета FlyingEyeStats
    [SerializeField] LayerMask groundMask;                               // слой земли: чтобы понять, что врезались в землю
    [SerializeField] Color windUpColor = new Color(0.89f, 0.29f, 0.29f); // красный во время замаха

    [Header("Debug")]
    [SerializeField] TMP_Text stateLabel;                                // текст состояния над головой

    State state;                                                         // что делает сейчас
    float stateTimer;                                                    // сколько секунд в состоянии
    float nextAttackTime;                                                ///// раньше этого времени не атакует (перерыв между атаками)
    bool hitThisAttack;                                                  // уже ударил в этой атаке?
    Vector3 home;                                                        ///// "дом" — точка, над которой парит и куда возвращается
    Vector3 windUpStart;                                                 // где стоял в начале замаха
    Vector3 diveTarget;                                                  ///// куда пикировать (где был игрок в начале замаха)

    SpriteRenderer sr;                                                   // картинка
    PlayerHealth player;                                                 // игрок
    Color baseColor;                                                     // обычный цвет

    void Awake()
    {
        GetComponent<EnemyHealth>().Setup(stats.maxHealth, stats.scoreValue);   ///// HP и очки из stats
    }

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();                             // находим картинку
        player = FindFirstObjectByType<PlayerHealth>();                  // ищем игрока
        baseColor = sr.color;                                            // запоминаем цвет
        home = transform.position;                                       ///// где поставили — там и дом
        ChangeState(State.Hover);                                        // начинаем с парения
    }

    void Update()                                                        // каждый кадр
    {
        stateTimer += Time.deltaTime;                                    // таймер состояния
        bool playerAlive = player != null && !player.IsDead;             // игрок жив?

        switch (state)
        {
            case State.Hover:                                            // ПАРИТ
                transform.position = home + Vector3.up * Mathf.Sin(Time.time * stats.hoverSpeed) * stats.hoverAmplitude;   ///// Sin даёт -1..1 -> плавно качается вверх-вниз над домом
                if (playerAlive && Time.time >= nextAttackTime           // игрок жив и перерыв прошёл
                    && Vector2.Distance(transform.position, player.transform.position) < stats.detectRange   ///// замечает игрока просто по расстоянию
                    && EnemyUtils.IsOnScreen(transform.position))        ///// и только если глаз виден на экране (честно)
                {
                    ChangeState(State.WindUp);                           // -> замах
                }
                break;

            case State.WindUp:                                           ///// ЗАМАХ: дрожит и краснеет
                transform.position = windUpStart + (Vector3)(Random.insideUnitCircle * stats.shakeAmount);   ///// каждый кадр случайный маленький сдвиг = дрожь
                sr.flipX = player != null && player.transform.position.x < transform.position.x;   // смотрим в сторону игрока
                if (stateTimer >= stats.windUpTime)                      // замах закончился?
                {
                    transform.position = windUpStart;                    // возвращаемся в точку без дрожи
                    ChangeState(State.Dive);                             // -> пике
                }
                break;

            case State.Dive:                                             // ПИКЕ
                transform.position = Vector3.MoveTowards(transform.position, diveTarget, stats.diveSpeed * Time.deltaTime);   ///// летим к ЗАПОМНЕННОЙ точке (игрок может увернуться)
                TryHitPlayer();                                          // пробуем ударить
                bool reached = Vector3.Distance(transform.position, diveTarget) < 0.05f;   // долетели до точки?
                bool hitGround = Physics2D.OverlapCircle(transform.position, 0.2f, groundMask) != null;   // врезались в землю? (маленький круг касается земли)
                if (reached || hitGround || hitThisAttack || stateTimer >= stats.maxDiveTime)   ///// любое из 4 условий -> пике закончено
                    ChangeState(State.Return);                           // -> домой
                break;

            case State.Return:                                           // ВОЗВРАТ
                transform.position = Vector3.MoveTowards(transform.position, home, stats.returnSpeed * Time.deltaTime);   // летим домой
                if (Vector3.Distance(transform.position, home) < 0.05f)  // долетели?
                {
                    nextAttackTime = Time.time + stats.cooldownTime;     ///// ставим перерыв перед следующей атакой
                    ChangeState(State.Hover);                            // -> снова парим
                }
                break;
        }
    }

    void ChangeState(State next)                                         ///// смена состояния
    {
        state = next;                                                    // новое состояние
        stateTimer = 0f;                                                 // таймер с нуля
        sr.color = next == State.WindUp ? windUpColor : baseColor;       // замах -> красный

        if (next == State.WindUp)                                        // начало замаха:
        {
            windUpStart = transform.position;                            // запоминаем, где стоим
            diveTarget = player.transform.position;                      ///// запоминаем, где СЕЙЧАС игрок — туда и полетим
            hitThisAttack = false;                                       // новая атака
            Sfx.Play(Sound.WindupEye);                                   ///// звук замаха
        }
        if (stateLabel != null) stateLabel.text = next.ToString();       // текст состояния
    }

    void TryHitPlayer()                                                  // как у гоблина
    {
        if (hitThisAttack || player == null) return;                     // уже ударил -> выходим
        if (Vector2.Distance(transform.position, player.transform.position) < stats.hitRadius)   // близко?
        {
            hitThisAttack = true;                                        // отметили удар
            player.TakeDamage(stats.damage, transform.position);         // урон игроку
        }
    }

    void OnDrawGizmosSelected()                                          // подсказка в редакторе
    {
        Gizmos.color = Color.magenta;                                    // розовый
        if (stats != null) Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, stats.detectRange);   // круг = на каком расстоянии замечает игрока
    }
}
