using TMPro;                                                             // для текста над врагом
using UnityEngine;                                                       // подключаем Unity

[RequireComponent(typeof(EnemyVision))]                                  ///// лучнику нужны глаза (EnemyVision)
public class ArcherEnemy : MonoBehaviour                                 // лучник: стоит на месте и стреляет
{
    enum State { Idle, Aim, Shoot, Cooldown }                            ///// МАШИНА СОСТОЯНИЙ: ждёт, целится, стреляет, перезаряжается

    [SerializeField] ArcherStats stats;                                  ///// числа из ассета ArcherStats

    [Header("Idle")]
    [SerializeField] int startFacing = -1;                               // в какую сторону смотрит в начале

    [Header("Attack")]
    [SerializeField] Projectile arrowPrefab;                             ///// префаб стрелы (шаблон, из которого делаем копии)
    [SerializeField] Vector2 bowOffset = new Vector2(0.5f, 0.2f);        // где лук относительно лучника
    [SerializeField] LineRenderer aimLine;                               ///// линия прицела (красная линия к игроку)
    [SerializeField] Color windUpColor = new Color(0.89f, 0.29f, 0.29f); // красный во время прицела

    [Header("Debug")]
    [SerializeField] TMP_Text stateLabel;                                // текст состояния

    State state;                                                         // что делает сейчас
    float stateTimer;                                                    // сколько секунд в состоянии
    int facing;                                                          // куда смотрит
    Vector2 aimDirection;                                                ///// направление выстрела (запоминаем во время прицела)

    SpriteRenderer sr;                                                   // картинка
    EnemyVision vision;                                                  // глаза
    PlayerHealth player;                                                 // игрок
    Color baseColor;                                                     // обычный цвет

    void Awake()
    {
        GetComponent<EnemyHealth>().Setup(stats.maxHealth, stats.scoreValue);   ///// HP и очки из stats
        GetComponent<EnemyVision>().Setup(stats.viewDistance, stats.viewAngle); ///// дальность и угол зрения из stats
    }

    public void SetStartFacing(int dir)                                  // LevelLoader говорит, куда смотреть в начале
    {
        startFacing = dir;
    }

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();                             // находим компоненты
        vision = GetComponent<EnemyVision>();
        player = FindFirstObjectByType<PlayerHealth>();                  // ищем игрока
        baseColor = sr.color;                                            // запоминаем цвет
        Face(startFacing);                                               // поворачиваемся
        ChangeState(State.Idle);                                         // начинаем с ожидания
    }

    void Update()                                                        // каждый кадр
    {
        stateTimer += Time.deltaTime;                                    // таймер состояния
        bool playerAlive = player != null && !player.IsDead;             // игрок жив?
        bool sees = playerAlive && vision.CanSee(facing);                ///// вижу игрока?

        switch (state)
        {
            case State.Idle:                                             // ЖДЁТ
                if (stateTimer >= stats.turnInterval) { Face(-facing); stateTimer = 0f; }   ///// каждые turnInterval секунд поворачивается в другую сторону (оглядывается)
                if (sees && EnemyUtils.IsOnScreen(transform.position)) ChangeState(State.Aim);   ///// видит игрока и сам на экране -> целится
                break;

            case State.Aim:                                              ///// ЦЕЛИТСЯ (это его "замах")
                if (!sees) { ChangeState(State.Idle); break; }           ///// игрок спрятался -> выстрела не будет
                Face(player.transform.position.x > transform.position.x ? 1 : -1);   // поворачиваемся к игроку
                Vector2 bow = BowPosition();                             // где лук
                aimDirection = ((Vector2)player.transform.position - bow).normalized;   ///// направление от лука к игроку; normalized = длина 1 (только направление)
                aimLine.SetPosition(0, bow);                             // начало линии = лук
                aimLine.SetPosition(1, player.transform.position);       // конец линии = игрок
                float blink = Mathf.Lerp(6f, 20f, stateTimer / stats.windUpTime);   ///// скорость мигания растёт от 6 до 20 к моменту выстрела
                aimLine.enabled = Mathf.Sin(stateTimer * blink) > -0.3f; ///// линия мигает всё быстрее = предупреждение игроку
                if (stateTimer >= stats.windUpTime) ChangeState(State.Shoot);   // прицелился -> стреляет
                break;

            case State.Shoot:                                            // СТРЕЛЯЕТ (длится 1 кадр)
                if (arrowPrefab != null)                                 // есть префаб стрелы?
                {
                    Projectile arrow = Instantiate(arrowPrefab, BowPosition(), Quaternion.identity);   ///// Instantiate = создаём копию стрелы у лука
                    arrow.Launch(aimDirection, stats.arrowSpeed, stats.arrowDamage);   ///// запускаем: направление, скорость, урон
                    Sfx.Play(Sound.Arrow);                               // звук выстрела
                }
                ChangeState(State.Cooldown);                             // -> перезарядка
                break;

            case State.Cooldown:                                         // ПЕРЕЗАРЯДКА
                if (stateTimer >= stats.cooldownTime)                    // перезарядился?
                    ChangeState(sees ? State.Aim : State.Idle);          // видит -> снова целится, иначе ждёт
                break;
        }
    }

    void ChangeState(State next)                                         ///// смена состояния
    {
        state = next;                                                    // новое состояние
        stateTimer = 0f;                                                 // таймер с нуля
        sr.color = next == State.Aim ? windUpColor : baseColor;          // прицел -> красный
        if (aimLine != null) aimLine.enabled = next == State.Aim;        // линия видна только во время прицела
        if (next == State.Aim) Sfx.Play(Sound.WindupArcher);             ///// звук натягивания лука = предупреждение
        if (stateLabel != null) stateLabel.text = next.ToString();       // текст состояния
    }

    Vector2 BowPosition()                                                // где лук
    {
        return (Vector2)transform.position + new Vector2(bowOffset.x * facing, bowOffset.y);   ///// * facing -> лук с той стороны, куда смотрит
    }

    void Face(int dir)                                                   // повернуться
    {
        facing = dir;
        sr.flipX = dir < 0;                                              // влево -> отражаем картинку
    }
}
