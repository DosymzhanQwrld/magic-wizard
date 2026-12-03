using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float smoothTime = 0.15f;
    [SerializeField] float minX = 4f;
    [SerializeField] float maxX = 56f;
    [SerializeField] float baseY = 3.5f;
    [SerializeField] float lookUpMargin = 1f;

    float velocityX;
    float velocityY;
    Vector3 followPosition;
    bool hasFollowPosition;
    float shakeStrength;
    float shakeDuration;
    float shakeTimeLeft;

    public void SetBounds(float min, float max)
    {
        minX = min;
        maxX = max;
        if (target == null) return;
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(target.position.x, minX, maxX);
        transform.position = p;
        followPosition = p;
        hasFollowPosition = true;
    }

    public void Shake(float strength, float duration)
    {
        if (strength < shakeStrength * (shakeTimeLeft / Mathf.Max(shakeDuration, 0.0001f))) return;
        shakeStrength = strength;
        shakeDuration = duration;
        shakeTimeLeft = duration;
    }

    void LateUpdate()
    {
        if (!hasFollowPosition)
        {
            followPosition = transform.position;
            hasFollowPosition = true;
        }

        if (target != null)
        {
            float goalX = Mathf.Clamp(target.position.x, minX, maxX);
            float goalY = Mathf.Max(baseY, target.position.y + lookUpMargin);
            followPosition.x = Mathf.SmoothDamp(followPosition.x, goalX, ref velocityX, smoothTime);
            followPosition.y = Mathf.SmoothDamp(followPosition.y, goalY, ref velocityY, smoothTime);
        }

        Vector3 offset = Vector3.zero;
        if (shakeTimeLeft > 0f)
        {
            shakeTimeLeft -= Time.unscaledDeltaTime;
            float power = shakeStrength * Mathf.Clamp01(shakeTimeLeft / shakeDuration);
            offset = (Vector3)(Random.insideUnitCircle * power);
        }

        transform.position = followPosition + offset;
    }
}
