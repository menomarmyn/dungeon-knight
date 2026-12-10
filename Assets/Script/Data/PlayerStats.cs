using UnityEngine;

// Баланс героя. Числа живут в ассете Assets/Midterm/Data/Player.asset, а не
// в коде:
// поменял значение в Inspector — игра изменилась без правки скриптов.

[CreateAssetMenu(menuName = "Dungeon Knight/Player Stats", fileName = "Player")]
public class PlayerStats : ScriptableObject
{
    [Header("Movement")]
    public float moveSpeed;
    public float jumpForce;

    [Tooltip("Можно прыгнуть чуть позже, чем сошёл с края (сек).")]
    public float coyoteTime;

    [Tooltip("Нажатие прыжка чуть раньше приземления тоже считается (сек).")]
    public float jumpBuffer;

    [Tooltip("Отпустил кнопку раньше — скорость вверх умножается на это число.")]
    [Range(0f, 1f)]
    public float jumpCutMultiplier;

    [Header("Health")]
    public int maxHp;
    public float invincibleTime;
    public Vector2 knockback;
    public float knockbackTime;

    [Header("Shooting")]
    public float fireCooldown;

    // ---------- Финал (Sabina): рывок, стена, камера ----------

    [Header("Dash")]
    [Tooltip("Скорость рывка (единиц в секунду).")]
    public float dashSpeed;

    [Tooltip("Сколько длится рывок (сек).")]
    public float dashTime;

    [Tooltip("Перезарядка рывка (сек).")]
    public float dashCooldown;

    [Tooltip("Во время рывка урон не проходит.")]
    public bool dashInvincible;

    [Header("Wall")]
    [Tooltip("С какой скоростью максимум скользим вниз по стене.")]
    public float wallSlideSpeed;

    [Tooltip("Толчок прыжка от стены: x — от стены, y — вверх.")]
    public Vector2 wallJumpForce;

    [Tooltip("Сколько секунд после прыжка от стены джойстик не управляет героем.")]
    public float wallJumpLockTime;

    [Tooltip("На каком расстоянии сбоку ищем стену.")]
    public float wallCheckDistance;

    [Header("Camera")]
    [Tooltip("На сколько единиц камера смотрит вперёд.")]
    public float lookAhead;

    [Tooltip("Как быстро камера переезжает на другую сторону (единиц в секунду).")]
    public float lookAheadSpeed;

    [Tooltip("На сколько камера опускается при быстром падении.")]
    public float fallLookDown;

    [Tooltip("С какой скорости падения камера начинает смотреть вниз.")]
    public float fallLookDownSpeed;
}