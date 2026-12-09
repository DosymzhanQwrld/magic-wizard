using TMPro;                                                             // для текста над врагом (TMP_Text)
using UnityEngine;                                                       // подключаем Unity

[RequireComponent(typeof(Rigidbody2D), typeof(EnemyVision))]             ///// без Rigidbody2D (физика) и EnemyVision (глаза) гоблин не работает: Unity добавит их сам
public class GoblinEnemy : MonoBehaviour                                 // гоблин = враг, который ходит по земле
{
    enum State { Patrol, Chase, WindUp, Lunge, Cooldown }                ///// МАШИНА СОСТОЯНИЙ: патруль, погоня, замах, рывок, отдых

    [SerializeField] GoblinStats stats;                                  ///// все числа (скорости, урон, время) лежат в ассете GoblinStats, а не в коде

    [Header("Patrol (2D waypoints)")]                                    // заголовок в Inspector
    [SerializeField] Transform pointA;                                   // левая точка патруля
    [SerializeField] Transform pointB;                                   // правая точка патруля

    [Header("Attack")]
    [SerializeField] Color windUpColor = new Color(0.89f, 0.29f, 0.29f); // красный цвет во время замаха

    [Header("Debug")]
    [SerializeField] TMP_Text stateLabel;                                // текст над головой с названием состояния (для отладки)

    State state;                                                         ///// что гоблин делает сейчас
    float stateTimer;                                                    ///// сколько секунд он уже в этом состоянии
    float lastSeenTime = -999f;                                          // когда последний раз видел игрока (-999 = "давно")
    int facing = 1;                                                      // куда смотрит: 1 вправо, -1 влево
    bool hitThisAttack;                                                  ///// уже ударил в этой атаке? (чтобы урон был 1 раз)
    Transform patrolTarget;                                              // к какой точке сейчас идёт
    float minX, maxX;                                                    // края патруля, дальше не заходит

    Rigidbody2D rb;                                                      // физика (скорость)
    SpriteRenderer sr;                                                   // картинка (цвет, поворот)
    EnemyVision vision;                                                  // глаза
    PlayerHealth player;                                                 // игрок
    Color baseColor;                                                     // обычный цвет
    Vector3 baseScale;                                                   // обычный размер

    void Awake()                                                         // вызывается первым
    {
        GetComponent<EnemyHealth>().Setup(stats.maxHealth, stats.scoreValue);   ///// даём здоровью числа из stats: сколько HP и сколько очков за убийство
        GetComponent<EnemyVision>().Setup(stats.viewDistance, stats.viewAngle); ///// даём глазам дальность и угол из stats
    }

    public void SetPatrol(Transform a, Transform b)                      // LevelLoader вызывает это, когда ставит гоблина на уровень
    {
        pointA = a;                                                      // левая точка
        pointB = b;                                                      // правая точка
    }

    void Start()                                                         // вызывается после Awake, перед первым кадром
    {
        rb = GetComponent<Rigidbody2D>();                                // находим компоненты на этом же объекте
        sr = GetComponent<SpriteRenderer>();
        vision = GetComponent<EnemyVision>();
        player = FindFirstObjectByType<PlayerHealth>();                  // ищем игрока на сцене
        baseColor = sr.color;                                            // запоминаем обычный цвет
        baseScale = transform.localScale;                                // запоминаем обычный размер

        minX = Mathf.Min(pointA.position.x, pointB.position.x);          ///// левый край патруля
        maxX = Mathf.Max(pointA.position.x, pointB.position.x);          ///// правый край патруля
        patrolTarget = pointB;                                           // сначала идём к точке B
        ChangeState(State.Patrol);                                       // начинаем с патруля
    }

    void Update()                                                        ///// вызывается КАЖДЫЙ КАДР
    {
        stateTimer += Time.deltaTime;                                    ///// добавляем время кадра -> таймер считает секунды в состоянии
        bool playerAlive = player != null && !player.IsDead;             // игрок есть и жив?
        bool sees = playerAlive && vision.CanSee(facing);                ///// спрашиваем глаза: вижу игрока?
        if (sees) lastSeenTime = Time.time;                              // видим -> запоминаем время

        switch (state)                                                   ///// смотрим, в каком мы состоянии, и делаем нужное
        {
            case State.Patrol:                                           // ПАТРУЛЬ
                MoveTowards(patrolTarget.position.x, stats.patrolSpeed); // идём к точке медленно
                if (Mathf.Abs(transform.position.x - patrolTarget.position.x) < 0.1f)   // дошли до точки?
                    patrolTarget = patrolTarget == pointA ? pointB : pointA;            // меняем точку: A <-> B
                if (sees) ChangeState(State.Chase);                      ///// увидел игрока -> погоня
                break;

            case State.Chase:                                            // ПОГОНЯ
                if (!playerAlive) { ChangeState(State.Patrol); break; }  // игрок умер -> назад в патруль
                MoveTowards(player.transform.position.x, stats.chaseSpeed);   // бежим к игроку быстрее
                float distance = Mathf.Abs(player.transform.position.x - transform.position.x);   // расстояние до игрока по X
                if (sees && distance < stats.attackRange && EnemyUtils.IsOnScreen(transform.position))   ///// видит + близко + на экране -> можно атаковать (честно)
                    ChangeState(State.WindUp);                           // -> замах
                else if (Time.time - lastSeenTime > stats.loseSightTime) ///// не видел игрока дольше loseSightTime -> потерял
                    ChangeState(State.Patrol);                           // -> назад в патруль
                break;

            case State.WindUp:                                           ///// ЗАМАХ: предупреждение игроку перед ударом
                SetVelocityX(0f);                                        // стоим на месте
                float t = stateTimer / stats.windUpTime;                 // t растёт от 0 до 1 за время замаха
                transform.localScale = new Vector3(baseScale.x * (1f + 0.2f * t), baseScale.y * (1f - 0.3f * t), 1f);   ///// сплющиваемся: шире на 20%, ниже на 30%
                if (stateTimer >= stats.windUpTime) ChangeState(State.Lunge);   ///// время замаха вышло -> рывок
                break;

            case State.Lunge:                                            // РЫВОК
                SetVelocityX(facing * stats.lungeSpeed);                 ///// резко летим вперёд
                TryHitPlayer();                                          // пробуем ударить
                if (stateTimer >= stats.lungeTime) ChangeState(State.Cooldown);   // рывок закончился -> отдых
                break;

            case State.Cooldown:                                         // ОТДЫХ
                SetVelocityX(0f);                                        // стоим
                if (stateTimer >= stats.cooldownTime)                    // отдохнули?
                    ChangeState(sees ? State.Chase : State.Patrol);      // видим игрока -> погоня, иначе патруль
                break;
        }
    }

    void ChangeState(State next)                                         ///// ЕДИНСТВЕННОЕ место, где меняется состояние
    {
        state = next;                                                    // новое состояние
        stateTimer = 0f;                                                 ///// таймер с нуля: новое состояние считает своё время
        hitThisAttack = false;                                           ///// новая атака -> снова можно ударить один раз
        sr.color = next == State.WindUp ? windUpColor : baseColor;       ///// замах -> красный, иначе обычный цвет
        transform.localScale = baseScale;                                // возвращаем обычный размер
        if (next == State.WindUp) Sfx.Play(Sound.WindupGoblin);          ///// звук замаха: игрок слышит атаку заранее
        if (stateLabel != null) stateLabel.text = next.ToString();       // пишем название состояния над головой
    }

    void MoveTowards(float targetX, float speed)                         // идти к точке по X
    {
        float dx = targetX - transform.position.x;                       // сколько осталось и в какую сторону
        if (Mathf.Abs(dx) < 0.05f) { SetVelocityX(0f); return; }         // почти пришли -> стоп
        Face(dx > 0f ? 1 : -1);                                          // поворачиваемся в сторону цели
        SetVelocityX(facing * speed);                                    // едем
    }

    void SetVelocityX(float vx)                                          // задать скорость по X
    {
        float x = transform.position.x;                                  // где мы сейчас
        if ((x <= minX && vx < 0f) || (x >= maxX && vx > 0f)) vx = 0f;   ///// у края патруля и хотим дальше -> стоп. Поэтому гоблин не падает с уступа
        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);        ///// двигаем через физику; Y не трогаем, чтобы работала гравитация
    }

    void Face(int dir)                                                   // повернуться
    {
        facing = dir;                                                    // запоминаем направление
        sr.flipX = dir < 0;                                              // влево -> отражаем картинку
    }

    void TryHitPlayer()                                                  // попробовать ударить
    {
        if (hitThisAttack || player == null) return;                     ///// уже ударил в этой атаке -> выходим (урон только 1 раз)
        if (Vector2.Distance(transform.position, player.transform.position) < stats.hitRadius)   // игрок достаточно близко?
        {
            hitThisAttack = true;                                        // отмечаем, что ударил
            player.TakeDamage(stats.damage, transform.position);         ///// наносим урон; позиция нужна, чтобы отбросить игрока от гоблина
        }
    }
}
