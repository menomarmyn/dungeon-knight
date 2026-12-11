using UnityEngine;

// Камера сбоку следует за героем и не выходит за границы уровня.


[DefaultExecutionOrder(50)]
public class CameraFollow2D : MonoBehaviour
{
    public Transform target;

    public Vector2 offset = new Vector2(0f, 1.5f);

    public float smooth = 6f;

    // Границы уровня в мировых координатах.
    public float levelMinX = 0f;
    public float levelMaxX = 100f;

    public float minY = 5f;
    public float maxY = 20f;

    private Camera cam;

    // Финал (Sabina): числа берём из Player.asset через Player2D героя.
    private Player2D player;

    private Transform playerOf; // Для какого target мы искали Player2D (target ставит LevelLoader).

    private float lookX; // Текущий сдвиг камеры вперёд, плавно идёт к нужному.

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        // Финал (Sabina): находим Player2D один раз для каждого нового target.
        if (target != playerOf)
        {
            playerOf = target;
            player = target.GetComponent<Player2D>();
        }

        float lookY = 0f;

        if (player != null && player.stats != null)
        {
            PlayerStats s = player.stats;

            // Куда смотрит герой — туда и сдвигаем камеру.
            float wantX = (player.FacingLeft ? -1f : 1f) * s.lookAhead;

            // MoveTowards: с постоянной скоростью, без рывка при развороте.
            lookX = Mathf.MoveTowards(
                lookX,
                wantX,
                s.lookAheadSpeed * Time.deltaTime
            );

            // Быстро падаем — смотрим чуть ниже.
            if (player.VelocityY < -s.fallLookDownSpeed)
                lookY = -s.fallLookDown;
        }

        // Половина ширины кадра зависит от экрана телефона (aspect).
        float halfW = cam.orthographicSize * cam.aspect;

        float minX = levelMinX + halfW;
        float maxX = levelMaxX - halfW;

        float x = target.position.x + offset.x + lookX;

        x = minX > maxX
            ? (levelMinX + levelMaxX) / 2f
            : Mathf.Clamp(x, minX, maxX);

        float y = Mathf.Clamp(
            target.position.y + offset.y + lookY,
            minY,
            Mathf.Max(minY, maxY)
        );

        Vector3 wanted = new Vector3(x, y, transform.position.z);

        Vector3 pos = Vector3.Lerp(
            transform.position - CameraShake.Offset,
            wanted,
            smooth * Time.deltaTime
        );

        CameraShake.Tick();

        transform.position = pos + CameraShake.Offset;
    }
}

// Тряска камеры при уроне и рыке босса.
public static class CameraShake
{
    static float until;
    static float power;

    public static Vector3 Offset { get; private set; }

    // В редакторе выключена перезагрузка домена (Enter Play Mode Options), поэтому статические поля
    // переживают прошлый запуск, а Time.time снова начинается с 0. Старый until оставался в будущем —
    // и камера тряслась в начале уровня, пока время его не догоняло. Сбрасываем при каждом запуске игры.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        until = 0f;
        power = 0f;
        Offset = Vector3.zero;
    }

    public static void Shake(float duration, float magnitude)
    {
        until = Time.time + duration;
        power = magnitude;
    }

    public static void Tick()
    {
        Offset = Time.time < until
            ? (Vector3)(Random.insideUnitCircle * power)
            : Vector3.zero;
    }
}