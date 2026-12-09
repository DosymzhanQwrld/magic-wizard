using UnityEngine;                                                       // подключаем Unity

public class EnemyVision : MonoBehaviour                                 ///// "глаза" врага. Используют гоблин и лучник
{
    float viewDistance;                                                  // как далеко видит (приходит из stats)
    float viewAngle;                                                     // ширина конуса зрения в градусах (из stats)
    [SerializeField] LayerMask obstacleMask;                             ///// какие слои закрывают обзор (слой Ground). SerializeField = видно в Inspector
    [SerializeField] Vector2 eyeOffset = new Vector2(0f, 0.2f);          // глаза чуть выше центра спрайта

    public Transform Player { get; private set; }                        // ссылка на игрока; читать могут все, менять только этот скрипт
    public bool LastResult { get; private set; }                         // последний ответ "вижу / не вижу"

    int lastFacing = 1;                                                  // куда смотрел в последний раз (для рисования конуса)

    void Awake()                                                         // Awake = вызывается первым, когда объект появился
    {
        PlayerHealth p = FindFirstObjectByType<PlayerHealth>();          // ищем на сцене игрока по его компоненту PlayerHealth
        if (p != null) Player = p.transform;                             // нашли -> запоминаем его Transform (позицию)
    }

    public void Setup(float distance, float angle)                       ///// враг сам передаёт сюда числа из своих stats
    {
        viewDistance = distance;                                         // сохраняем дальность
        viewAngle = angle;                                               // сохраняем угол
    }

    public bool CanSee(int facing)                                       ///// враг спрашивает каждый кадр: "вижу игрока?" facing: 1 = вправо, -1 = влево
    {
        lastFacing = facing;                                             // запоминаем направление
        LastResult = Check(facing);                                      // делаем саму проверку
        return LastResult;                                               // возвращаем ответ
    }

    bool Check(int facing)                                               ///// сама проверка из 3 шагов
    {
        if (Player == null) return false;                                // игрока нет -> не вижу

        Vector2 eye = (Vector2)transform.position + eyeOffset;           // точка глаз врага
        Vector2 toPlayer = (Vector2)Player.position - eye;               // стрелка от глаз к игроку

        if (toPlayer.magnitude > viewDistance) return false;             ///// ШАГ 1: дистанция. magnitude = длина стрелки. Далеко -> не вижу
        if (Vector2.Angle(new Vector2(facing, 0f), toPlayer) > viewAngle * 0.5f) return false;   ///// ШАГ 2: угол. Игрок вне конуса (за спиной) -> не вижу

        RaycastHit2D hit = Physics2D.Linecast(eye, Player.position, obstacleMask);   ///// ШАГ 3: невидимая линия от глаз до игрока, ищем стену на слое obstacleMask
        Debug.DrawLine(eye, Player.position, hit.collider == null ? Color.yellow : Color.gray);   // в Scene view: жёлтая = вижу, серая = стена мешает
        return hit.collider == null;                                     ///// линия ни во что не упёрлась -> вижу (true)
    }

    void OnDrawGizmosSelected()                                          // рисует подсказку в редакторе, когда врага выделили
    {
        Vector3 eye = transform.position + (Vector3)eyeOffset;           // точка глаз
        Vector3 forward = new Vector3(lastFacing, 0f, 0f);               // направление взгляда
        Vector3 up = Quaternion.Euler(0, 0, viewAngle * 0.5f) * forward;     // верхняя граница конуса (поворот на +половину угла)
        Vector3 down = Quaternion.Euler(0, 0, -viewAngle * 0.5f) * forward;  // нижняя граница конуса (поворот на -половину угла)
        Gizmos.color = Color.yellow;                                     // рисуем жёлтым
        Gizmos.DrawLine(eye, eye + up * viewDistance);                   // верхняя линия конуса
        Gizmos.DrawLine(eye, eye + down * viewDistance);                 // нижняя линия конуса
        Gizmos.DrawWireSphere(eye, viewDistance);                        // круг = дальность зрения
    }
}
