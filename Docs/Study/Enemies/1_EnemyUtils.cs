using UnityEngine;                                                       // подключаем Unity (Vector3, Camera и т.д.)

public static class EnemyUtils                                           // static = объект создавать не нужно, вызываем EnemyUtils.IsOnScreen(...)
{
    public static bool IsOnScreen(Vector3 worldPosition, float margin = 0.05f)   ///// главный вопрос: видит ли игрок врага на экране? margin = отступ 5% от края
    {
        Camera cam = Camera.main;                                        // берём главную камеру
        if (cam == null) return true;                                    // камеры нет -> считаем, что виден (чтобы не сломать игру)
        Vector3 v = cam.WorldToViewportPoint(worldPosition);             ///// переводим позицию в мире в координаты экрана: 0 = левый/нижний край, 1 = правый/верхний
        return v.x > margin && v.x < 1f - margin && v.y > margin && v.y < 1f - margin;   ///// true, если точка внутри экрана (не ближе 5% к краю)
    }
}
