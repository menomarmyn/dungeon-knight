using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

// Герой: бег, прыжок, сбор кристаллов. Управление через Input System (PlayerInput).
// Джойстик на экране — это виртуальный геймпад, поэтому он работает через те же Actions, что и клавиатура.
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerInput))]
public class Player2D : MonoBehaviour
{
    public PlayerStats stats;            // Баланс героя: Assets/Midterm/Data/Player.asset.
    public LayerMask groundMask;         // Слой Ground: тайлы, уступы, движущиеся платформы.
    public float deathY;                 // Ниже этой высоты — падение в яму (ставит LevelLoader по карте).
    public AudioClip jumpClip;
    public AudioClip dashClip;

    public int Crystals { get; private set; }

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private Collider2D col;
    private Health health;
    private PlayerInput playerInput;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction dashAction;

    private bool onGround;
    private float lastGroundTime = -10f;
    private float lastJumpPress = -10f;
    private float knockbackUntil;
    private MovingPlatform platform;     // Платформа под ногами (если есть).
    private float lastVelY;             // Скорость по Y в прошлом шаге физики — для пыли при приземлении.
    private bool isDashing;
    private float dashEndTime;   // Когда рывок закончится.
    private float nextDashTime;  // Раньше этого времени новый рывок нельзя (перезарядка).
    private float dashDir;       // -1 влево, 1 вправо.
    private float baseGravity;   // Обычная гравитация героя (3), во время рывка ставим 0.
    private bool airDashUsed;    // В воздухе уже был рывок - ждём приземления.
    private int wallSide;           // -1 стена слева, 1 справа, 0 — стены нет.
    private bool wallSliding;       // Скользим вниз по стене.
    private float wallJumpLockUntil; // До этого времени джойстик не управляет героем.

    public bool FacingLeft => sr.flipX;
    public bool IsDashing => isDashing;

    public float DashReady01 => stats.dashCooldown <= 0f
        ? 1f
        : Mathf.Clamp01(1f - (nextDashTime - Time.time) / stats.dashCooldown);

    // Скорость по Y — для камеры (шаг 6).
    public float VelocityY => rb.linearVelocity.y;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        health = GetComponent<Health>();
        playerInput = GetComponent<PlayerInput>();
        baseGravity = rb.gravityScale;
    }

    void Start()
    {
        // Берём действия из Actions asset, который назначен в PlayerInput.
        moveAction = playerInput.actions["Move"];
        jumpAction = playerInput.actions["Jump"];
        dashAction = playerInput.actions["Dash"];

        // Привязываем к игроку все устройства, включая виртуальный геймпад экранного джойстика.
        foreach (InputDevice device in InputSystem.devices)
            PairDevice(device);
        InputSystem.onDeviceChange += OnDeviceChange;

        if (HUD.Instance != null)
            HUD.Instance.SetCrystals(Crystals, ExitPortal.Required);
    }

    void OnDestroy()
    {
        InputSystem.onDeviceChange -= OnDeviceChange;
    }

    void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (change == InputDeviceChange.Added)
            PairDevice(device);
    }

    void PairDevice(InputDevice device)
    {
        if (playerInput.user.valid && !System.Linq.Enumerable.Contains(playerInput.user.pairedDevices, device))
            InputUser.PerformPairingWithDevice(device, playerInput.user);
    }

    void Update()
    {
        if (PauseMenu.IsPaused)
            return; // На паузе не читаем управление.

        float x = moveAction.ReadValue<Vector2>().x;

        // Запоминаем момент нажатия прыжка (буфер прыжка).
        if (jumpAction.WasPressedThisFrame())
            lastJumpPress = Time.time;

        if (wallSliding && !isDashing && Time.time - lastJumpPress <= stats.jumpBuffer)
        WallJump();

        bool canJump = Time.time - lastGroundTime <= stats.coyoteTime;
        if (Time.time - lastJumpPress <= stats.jumpBuffer && canJump && !isDashing)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, stats.jumpForce);
            lastJumpPress = -10f;
            lastGroundTime = -10f;
            onGround = false;
            GameAudio.Play(jumpClip);
        }

        // Отпустил кнопку раньше — прыжок ниже (управляемая высота прыжка).
        if (jumpAction.WasReleasedThisFrame() && rb.linearVelocity.y > 0f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * stats.jumpCutMultiplier);

        // Финал (Sabina): рывок по кнопке Dash (Shift или кнопка DASH на экране).
        if (dashAction.WasPressedThisFrame())
        TryDash();

        // Передаём параметры аниматору.
        anim.SetFloat("Speed", Mathf.Abs(x));
        anim.SetBool("Grounded", onGround);
        anim.SetFloat("VelY", rb.linearVelocity.y);

        // Поворачиваем героя по направлению движения (flipX).
        // Финал: во время рывка не поворачиваемся.

        if (!isDashing & Time.time >= wallJumpLockUntil)
        {
            if (x > 0.1f)
                sr.flipX = false;
            else if (x < -0.1f)
                sr.flipX = true;
        }

        // Падение в яму = смерть и перезапуск уровня.
        if (transform.position.y < deathY)
        {
            Debug.Log("Fell into a pit at x=" + transform.position.x.ToString("0.0"));
            health.GameOver();
        }
    }

    void FixedUpdate()
    {
        bool wasOnGround = onGround;
        CheckGround();
        if (onGround)
        airDashUsed = false; // Коснулся земли - рывок в воздухе снова доступен.

        // Неделя 13: приземлился после быстрого падения — облачко пыли у ног.
        if (!wasOnGround && onGround && lastVelY < -Juice.S.landMinFallSpeed)
            Juice.Burst(Juice.S.landDust, new Vector3(col.bounds.center.x, col.bounds.min.y, 0f));
        lastVelY = rb.linearVelocity.y;

        // Финал (Sabina): во время рывка держим скорость рывка, гравитации нет.

        if (isDashing)
        {
            if (Time.time < dashEndTime)
            {
                rb.linearVelocity = new Vector2(
                    dashDir * stats.dashSpeed,
                    0f
                );

                return;
            }

            EndDash(); // Время вышло — дальше обычное движение.
        }

        if (Time.time < knockbackUntil)
            return; // Во время отбрасывания не управляем скоростью.

        float x = moveAction.ReadValue<Vector2>().x;
        CheckWall(x);
        if (Time.time < wallJumpLockUntil)
            return; // Сразу после прыжка от стены даём герою отлететь,
                    // джойстик пока не мешает.
        Vector2 v = new Vector2(x * stats.moveSpeed, rb.linearVelocity.y);

        // Стоим на движущейся платформе — едем вместе с ней.
        if (platform != null)
        {
            v.x += platform.Velocity.x;
            if (platform.Velocity.y < 0f && v.y <= 0.01f)
                v.y = platform.Velocity.y;
        }
        // Скользим по стене — падаем не быстрее wallSlideSpeed.
        if (wallSliding && v.y < -stats.wallSlideSpeed)
            v.y = -stats.wallSlideSpeed;
        rb.linearVelocity = v;
    }

    // Проверяем землю небольшим прямоугольником под ногами.
    void CheckGround()
    {
        Bounds b = col.bounds;
        Vector2 feet = new Vector2(b.center.x, b.min.y);
        Collider2D hit = Physics2D.OverlapBox(feet, new Vector2(b.size.x * 0.9f, 0.12f), 0f, groundMask);

        onGround = hit != null && rb.linearVelocity.y <= 0.1f;
        platform = onGround ? hit.GetComponent<MovingPlatform>() : null;
        if (onGround)
            lastGroundTime = Time.time;
    }

    // Финал (Sabina): ищем стену сбоку тем же способом, что и землю,
    // маленьким прямоугольником.

    void CheckWall(float x)
    {
        wallSide = 0;
        wallSliding = false;

        if (onGround || Mathf.Abs(x) < 0.1f)
            return; // Скользим только в воздухе и только если жмём в сторону стены.

        int side = x > 0f ? 1 : -1;

        Bounds b = col.bounds;
        float edgeX = side > 0 ? b.max.x : b.min.x;

        Vector2 center = new Vector2(
            edgeX + side * stats.wallCheckDistance / 2f,
            b.center.y
        );

        // Высота 60% героя: не задеваем пол под ногами и потолок над головой.
        Vector2 size = new Vector2(
            stats.wallCheckDistance,
            b.size.y * 0.6f
        );

        Collider2D hit = Physics2D.OverlapBox(
            center,
            size,
            0f,
            groundMask
        );

        // Уступы, сквозь которые прыгаем снизу (PlatformEffector2D), — это не стена.
        if (hit == null || hit.GetComponent<PlatformEffector2D>() != null)
            return;

        wallSide = side;

        wallSliding = rb.linearVelocity.y <= 0f; // Скользим только вниз; вверх летим как обычно.

        if (wallSliding)
            airDashUsed = false; // Коснулся стены — рывок в воздухе снова есть.
    }

    // Прыжок от стены: вверх и в сторону от неё.

    void WallJump()
    {
        rb.linearVelocity = new Vector2(
            -wallSide * stats.wallJumpForce.x,
            stats.wallJumpForce.y
        );

        sr.flipX = wallSide > 0; // Стена справа — смотрим влево, и наоборот.

        wallJumpLockUntil = Time.time + stats.wallJumpLockTime;

        lastJumpPress = -10f; // Нажатие потрачено, обычный прыжок не сработает.

        wallSliding = false;
        wallSide = 0;

        GameAudio.Play(jumpClip);
    }

    void TryDash()
    {
        if (isDashing || Time.time < nextDashTime)
            return; // Уже в рывке или перезарядка.

        if (!onGround && airDashUsed)
            return; // В воздухе — только один рывок до приземления.

        if (!onGround)
            airDashUsed = true;

        isDashing = true;

        dashEndTime = Time.time + stats.dashTime;
        nextDashTime = Time.time + stats.dashCooldown;

        dashDir = sr.flipX ? -1f : 1f; // Рывок туда, куда смотрим.
        if (wallSliding)
            dashDir = -wallSide; // Со стены рвёмся от неё, а не в неё.
        wallSliding = false;

        rb.gravityScale = 0f; // Летим ровно по прямой.

        rb.linearVelocity = new Vector2(
            dashDir * stats.dashSpeed,
            0f
        );
        // Шаг 3: защита, звук и пыль.
        if (stats.dashInvincible && health != null)
            health.BlockDamageFor(stats.dashTime);

        GameAudio.Play(dashClip);

        // Облачко у ног — тот же эффект, что при приземлении (Неделя 13, Juice).
        Juice.Burst(
            Juice.S.landDust,
            new Vector3(col.bounds.center.x, col.bounds.min.y, 0f)
        );
    }

    // Конец рывка: возвращаем гравитацию.

    void EndDash()
    {
        if (!isDashing)
            return;

        isDashing = false;
        rb.gravityScale = baseGravity;
    }


    // Отбрасывание при получении урона (вызывает Health).
    public void Knockback(Vector2 from)
    {   
        EndDash(); 
        float dir = transform.position.x < from.x ? -1f : 1f;
        rb.linearVelocity = new Vector2(dir * stats.knockback.x, stats.knockback.y);
        knockbackUntil = Time.time + stats.knockbackTime;
    }

    public void AddCrystal()
    {
        Crystals++;
        if (HUD.Instance != null)
            HUD.Instance.SetCrystals(Crystals, ExitPortal.Required);
    }

    // Отключаем управление (смерть, переход на другой уровень).
    public void Freeze()
    {   
        EndDash(); 
        enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        Shooter s = GetComponent<Shooter>();
        if (s != null)
            s.enabled = false;
    }

    // Неделя 14–15: возрождение после rewarded-рекламы — управление снова включено.
    public void Unfreeze()
    {
        enabled = true;
        rb.bodyType = RigidbodyType2D.Dynamic;
        Shooter s = GetComponent<Shooter>();
        if (s != null)
            s.enabled = true;
    }
}
