using System.Collections;                                                // для корутин (IEnumerator)
using TMPro;                                                             // для текста над врагом
using UnityEngine;                                                       // подключаем Unity

[RequireComponent(typeof(EnemyHealth))]                                  // боссу нужно здоровье
public class BossEnemy : MonoBehaviour                                   ///// босс Flying Demon на Level 3
{
    enum State { Sleep, Fly, WindUp, Shoot, Dead }                       ///// МАШИНА СОСТОЯНИЙ: спит, летает, замах, выстрел, мёртв

    [SerializeField] BossStats stats;                                    ///// числа из ассета BossStats
    [SerializeField] string bossName = "FLYING DEMON";                   // имя на полоске HP
    [SerializeField] Projectile projectilePrefab;                        // префаб огненного шара
    [SerializeField] Vector2 mouthOffset = new Vector2(1.2f, 0.2f);      // где рот (откуда летят шары)
    [SerializeField] Color windUpColor = new Color(1f, 0.45f, 0.45f);    // красный при замахе
    [SerializeField] Color enragedColor = new Color(1f, 0.75f, 0.6f);    // оранжеватый цвет во второй фазе

    [Header("Animation")]
    [SerializeField] Sprite[] flyFrames;                                 // кадры полёта
    [SerializeField] Sprite[] attackFrames;                              // кадры атаки
    [SerializeField] Sprite[] deathFrames;                               // кадры смерти
    [SerializeField] float framesPerSecond = 10f;                        // скорость анимации

    [Header("Debug")]
    [SerializeField] TMP_Text stateLabel;                                // текст состояния

    State state;                                                         // что делает сейчас
    float stateTimer;                                                    // сколько секунд в состоянии
    float nextShotTime;                                                  // когда следующий выстрел
    bool enraged;                                                        ///// вторая фаза (ярость) включена?
    int moveDir = -1;                                                    // куда летит: -1 влево, 1 вправо
    int facing = -1;                                                     // куда смотрит
    float leftX;                                                         // левая граница полёта
    float rightX;                                                        // правая граница полёта
    float activateX;                                                     ///// когда игрок дойдёт до этого X, босс проснётся
    float baseY;                                                         // базовая высота

    EnemyHealth health;                                                  // здоровье
    SpriteRenderer sr;                                                   // картинка
    PlayerHealth player;                                                 // игрок
    BossHealthBar bar;                                                   // полоска HP наверху экрана
    Color baseColor;                                                     // обычный цвет

    Sprite[] clip;                                                       // какая анимация играет сейчас
    int frame;                                                           // номер кадра
    float frameTimer;                                                    // таймер кадра
    bool loopClip = true;                                                // крутить по кругу?

    float Multiplier => enraged ? stats.phase2SpeedMultiplier : 1f;      ///// ГЛАВНОЕ: ярость -> множитель 2, иначе 1. Им ускоряется всё

    public void Setup(float left, float right, float activationX, BossHealthBar healthBar)   // LevelLoader передаёт границы и полоску
    {
        leftX = left;
        rightX = right;
        activateX = activationX;
        bar = healthBar;
    }

    void Awake()
    {
        health = GetComponent<EnemyHealth>();                            // находим здоровье
        health.Setup(stats.maxHealth, stats.scoreValue);                 // HP и очки из stats
        health.SoundPitch = 0.7f;                                        // звук удара ниже (босс большой)
        health.Damaged += OnDamaged;                                     ///// СОБЫТИЕ: когда ранен -> вызвать OnDamaged
        health.Died += OnDied;                                           ///// СОБЫТИЕ: когда умер -> вызвать OnDied
    }

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();                             // картинка
        player = FindFirstObjectByType<PlayerHealth>();                  // игрок
        baseColor = sr.color;                                            // цвет
        baseY = transform.position.y;                                    // высота
        if (rightX <= leftX)                                             // границы не заданы?
        {
            leftX = transform.position.x - 5f;                           // по умолчанию 5 единиц влево
            rightX = transform.position.x + 5f;                          // и 5 вправо
        }
        PlayClip(flyFrames, true);                                       // анимация полёта
        ChangeState(State.Sleep);                                        // начинаем со сна
    }

    void Update()                                                        // каждый кадр
    {
        Animate();                                                       // листаем кадры анимации
        if (state == State.Dead) return;                                 // мёртв -> больше ничего

        stateTimer += Time.deltaTime;                                    // таймер
        bool playerAlive = player != null && !player.IsDead;             // игрок жив?
        if (playerAlive) Face(player.transform.position.x > transform.position.x ? 1 : -1);   // всегда смотрит на игрока

        switch (state)
        {
            case State.Sleep:                                            // СПИТ
                Hover(0f);                                               // просто покачивается на месте
                if (playerAlive && player.transform.position.x >= activateX && EnemyUtils.IsOnScreen(transform.position))   ///// игрок дошёл до activateX и босс на экране -> просыпается
                {
                    if (bar != null) bar.Show(bossName);                 // показываем полоску HP
                    nextShotTime = Time.time + stats.shootInterval;      // первый выстрел не сразу
                    ChangeState(State.Fly);                              // -> летать
                }
                break;

            case State.Fly:                                              // ЛЕТАЕТ
                Hover(stats.flySpeed * Multiplier);                      ///// скорость * множитель (в ярости в 2 раза быстрее)
                if (playerAlive && Time.time >= nextShotTime && EnemyUtils.IsOnScreen(transform.position))   // пора стрелять и на экране?
                    ChangeState(State.WindUp);                           // -> замах
                break;

            case State.WindUp:                                           ///// ЗАМАХ
                Hover(0f);                                               // останавливается
                sr.color = Mathf.Repeat(stateTimer * 12f, 1f) < 0.5f ? windUpColor : CurrentBaseColor();   ///// мигает красным (Repeat крутит 0..1 по кругу)
                if (stateTimer >= stats.windUpTime / Multiplier) ChangeState(State.Shoot);   ///// время замаха / множитель (в ярости замах в 2 раза короче)
                break;

            case State.Shoot:                                            // ВЫСТРЕЛ (1 кадр)
                Fire();                                                  // стреляем
                nextShotTime = Time.time + stats.shootInterval / Multiplier;   ///// пауза до следующего выстрела (в ярости короче)
                ChangeState(State.Fly);                                  // -> снова летать
                break;
        }
    }

    void Hover(float speed)                                              // полёт + покачивание
    {
        Vector3 p = transform.position;                                  // текущая позиция
        if (speed > 0f)                                                  // если надо лететь
        {
            p.x += moveDir * speed * Time.deltaTime;                     // сдвигаемся по X
            if (p.x <= leftX) { p.x = leftX; moveDir = 1; }              // упёрлись влево -> летим вправо
            if (p.x >= rightX) { p.x = rightX; moveDir = -1; }           // упёрлись вправо -> летим влево
        }
        p.y = baseY + Mathf.Sin(Time.time * stats.hoverSpeed) * stats.hoverAmplitude;   // покачивание вверх-вниз (Sin)
        transform.position = p;                                          // применяем
    }

    void Fire()                                                          ///// выстрел
    {
        if (projectilePrefab == null || player == null) return;          // нечем или не в кого стрелять

        Vector2 mouth = (Vector2)transform.position + new Vector2(mouthOffset.x * facing, mouthOffset.y);   // точка рта
        Vector2 aim = ((Vector2)player.transform.position - mouth).normalized;   // направление на игрока
        int count = enraged ? stats.phase2ProjectileCount : 1;           ///// в ярости 3 шара, иначе 1
        Sfx.Play(Sound.Fireball, 0.75f);                                 // звук (ниже обычного)

        for (int i = 0; i < count; i++)                                  // для каждого шара
        {
            float angle = (i - (count - 1) * 0.5f) * stats.phase2SpreadAngle;   ///// ВЕЕР: при 3 шарах i=0,1,2 -> -1,0,+1 * угол. Средний летит в игрока
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * aim;         // поворачиваем направление на этот угол
            Projectile shot = Instantiate(projectilePrefab, mouth, Quaternion.identity);   // создаём шар
            shot.Launch(dir, stats.projectileSpeed, stats.projectileDamage);   // запускаем
        }
    }

    void OnDamaged()                                                     ///// вызывается событием Damaged, когда босса ранили
    {
        if (bar != null) bar.SetFraction(health.Fraction);               // обновляем полоску HP (Fraction = доля от 0 до 1)
        if (!enraged && !health.IsDead && health.Fraction <= stats.phase2HealthFraction)   ///// HP упало до 50% -> включаем ярость (только 1 раз)
        {
            enraged = true;                                              ///// ВТОРАЯ ФАЗА
            if (bar != null) bar.SetEnraged(bossName + "  (ENRAGED)");   // на полоске пишем ENRAGED
            if (state != State.WindUp) sr.color = CurrentBaseColor();    // меняем цвет
            UpdateLabel();                                               // обновляем текст
        }
    }

    void OnDied()                                                        ///// вызывается событием Died
    {
        state = State.Dead;                                              // состояние "мёртв"
        sr.enabled = true;                                               // картинка видна
        sr.color = Color.white;                                          // обычный цвет
        if (bar != null) bar.SetFraction(0f);                            // полоска пустая
        if (stateLabel != null) stateLabel.text = "Dead";
        foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = false;   // выключаем коллайдеры: больше не бьёт и не получает урон
        StartCoroutine(DeathRoutine());                                  ///// запускаем корутину смерти
    }

    IEnumerator DeathRoutine()                                           ///// КОРУТИНА = функция, которая умеет ждать
    {
        PlayClip(deathFrames, false);                                    // анимация смерти один раз
        float length = deathFrames != null && deathFrames.Length > 0 ? deathFrames.Length / framesPerSecond : 0.5f;   // длина анимации в секундах
        yield return new WaitForSeconds(length + 0.5f);                  ///// ЖДЁМ, пока анимация доиграет (+ полсекунды)
        if (bar != null) bar.Hide();                                     // прячем полоску
        if (GameSession.Instance != null) GameSession.Instance.LevelComplete();   ///// ПОБЕДА: уровень пройден
        gameObject.SetActive(false);                                     // выключаем босса
    }

    void ChangeState(State next)                                         ///// смена состояния
    {
        state = next;                                                    // новое состояние
        stateTimer = 0f;                                                 // таймер с нуля
        sr.color = CurrentBaseColor();                                   // обычный цвет (или цвет ярости)
        if (next == State.WindUp)                                        // замах:
        {
            PlayClip(attackFrames, false);                               // анимация атаки
            Sfx.Play(Sound.WindupBoss, enraged ? 1.3f : 1f);             ///// звук замаха; в ярости выше (pitch 1.3)
        }
        else if (next == State.Fly || next == State.Sleep) PlayClip(flyFrames, true);   // иначе анимация полёта
        UpdateLabel();                                                   // текст
    }

    void UpdateLabel()                                                   // текст над головой
    {
        if (stateLabel == null) return;
        stateLabel.text = enraged ? state + " x" + stats.phase2SpeedMultiplier : state.ToString();   // в ярости пишем, например, "Fly x2"
    }

    Color CurrentBaseColor()                                             // обычный цвет сейчас
    {
        return enraged ? enragedColor : baseColor;                       // в ярости свой цвет
    }

    void Face(int dir)                                                   // повернуться
    {
        facing = dir;
        sr.flipX = dir > 0;                                              ///// наоборот, чем у других: спрайт босса нарисован смотрящим ВЛЕВО
    }

    void PlayClip(Sprite[] frames, bool loop)                            // включить анимацию
    {
        if (frames == null || frames.Length == 0) return;                // нет кадров -> ничего
        clip = frames;                                                   // какие кадры
        loopClip = loop;                                                 // по кругу или один раз
        frame = 0;                                                       // с первого кадра
        frameTimer = 0f;
        sr.sprite = clip[0];                                             // показываем первый кадр
    }

    void Animate()                                                       // листать кадры
    {
        if (clip == null || clip.Length == 0) return;
        frameTimer += Time.deltaTime;                                    // копим время
        if (frameTimer < 1f / framesPerSecond) return;                   // ещё рано менять кадр
        frameTimer = 0f;
        if (frame + 1 < clip.Length) frame++;                            // есть следующий кадр -> он
        else if (loopClip) frame = 0;                                    // кончились и по кругу -> с начала
        sr.sprite = clip[frame];                                         // показываем кадр
    }
}
