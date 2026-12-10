using UnityEngine;

// SKELETON SHIELDBEARER (Финал, Tamerlan). Ходит со щитом спереди: пули в щит не ранят.
// Конечный автомат (FSM):
// Patrol → (увидел игрока) → Guard → Advance → (близко) → WindUp → Swing → Recover → Guard / Patrol.
// Щит поднят в Patrol / Guard / Advance. В WindUp / Swing / Recover щит опущен — окно для игрока.
// Убить можно и сзади: если игрок перепрыгнул за спину, враг разворачивается не сразу (turnTime).
public class ShieldbearerEnemy : Enemy
{
    public enum State { Patrol, Guard, Advance, WindUp, Swing, Recover }

    [Header("Patrol (waypoints)")]
    public Vector2[] waypoints;            // Края платформы (задаёт LevelLoader). Пусто — ходит до стены или обрыва.

    [Header("Shield & attack sounds")]
    public AudioClip shieldClip;           // «Дзынь»: пуля попала в щит.
    public AudioClip swingClip;            // Свист удара.

    [Header("Sprites (Shieldbearer.png)")]
    public Sprite[] walkFrames;            // Шаги со щитом впереди.
    public Sprite openSprite;              // Щит опущен, дубина поднята (WindUp и Recover).
    public Sprite swingSprite;             // Удар.
    public float walkFrameTime = 0.25f;    // Скорость анимации шагов (это не баланс, а внешний вид).

    // Все числа баланса (скорости, время, дальность, урон) — в ассете Shieldbearer.asset.
    ShieldbearerStats S => (ShieldbearerStats)stats;

    [Header("Debug")]
    public State state = State.Patrol;

    private int waypoint;
    private float timer;
    private float lastSeen = -10f;
    private float behindSince = -1f;       // Когда игрок оказался за спиной (-1 — он спереди).
    private int dir = 1;                   // 1 — смотрит вправо, -1 — влево. Щит всегда спереди.
    private bool moved;                    // Сделал шаг в этом кадре физики — для анимации.

    Vector2 Facing => new Vector2(dir, 0f);

    // Щит поднят, пока враг не атакует.
    bool ShieldUp => state == State.Patrol || state == State.Guard || state == State.Advance;

    void FixedUpdate()
    {
        if (dead || PauseMenu.IsPaused)
            return;

        moved = false;
        bool sees = CanSeePlayer(Facing);
        if (sees)
            lastSeen = Time.time;

        switch (state)
        {
            case State.Patrol:
                Patrol();
                if (sees && OnScreen())
                {
                    state = State.Guard;   // Заметил — останавливается и закрывается щитом.
                    timer = S.guardTime;
                }
                break;

            case State.Guard:
                FacePlayer();
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f)
                    state = State.Advance;
                break;

            case State.Advance:
                if (Player == null || Time.time - lastSeen > S.loseSightTime)
                {
                    state = State.Patrol;  // Потерял игрока — возвращается к маршруту.
                    timer = 0f;
                    break;
                }
                FacePlayer();
                if (Mathf.Abs(Player.position.x - transform.position.x) > S.attackRange)
                    Move(dir * S.advanceSpeed);
                else if (sees && OnScreen())
                {
                    // Близко и игрок спереди: опускает щит и замахивается (честное предупреждение).
                    state = State.WindUp;
                    timer = S.windUp;
                    BeginWindUp();
                }
                break;

            case State.WindUp:
                timer -= Time.fixedDeltaTime;
                UpdateWindUp(timer);       // Мигает красным, над головой «!».
                if (timer <= 0f)
                {
                    EndWindUp();
                    state = State.Swing;
                    timer = S.swingTime;
                    SwingHit();            // Урон один раз — в начале удара.
                }
                break;

            case State.Swing:
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f)
                {
                    state = State.Recover;
                    timer = S.recoverTime;
                }
                break;

            case State.Recover:
                // Стоит открытым: щит опущен, можно стрелять спереди.
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f)
                {
                    bool remembers = Time.time - lastSeen < S.loseSightTime;
                    state = remembers ? State.Guard : State.Patrol;
                    timer = remembers ? S.guardTime : 0f;
                }
                break;
        }

        sr.flipX = dir < 0; // Спрайт нарисован смотрящим вправо.
        UpdateSprite();
    }

    // Удар перед собой: ранит игрока, если он спереди не дальше swingReach.
    void SwingHit()
    {
        GameAudio.Play(swingClip, 0.9f);
        if (Player == null)
            return;
        Vector2 d = PlayerCenter - (Vector2)transform.position;
        bool inFront = d.x * dir > -0.2f && d.x * dir <= S.swingReach;
        if (inFront && Mathf.Abs(d.y) < 1.2f)
        {
            Health h = Player.GetComponent<Health>();
            if (h != null)
                h.TakeDamage(S.swingDamage, transform.position);
        }
    }

    // Пуля героя. Щит спереди: если игрок стоит перед врагом и щит поднят — урона нет.
    // Стреляет только герой, поэтому сторону пули узнаём по тому, где стоит Player.
    public override void TakeHit(int dmg)
    {
        if (dead)
            return;
        if (ShieldUp && PlayerInFront())
        {
            GameAudio.Play(shieldClip, 0.8f);
            Juice.Burst(Juice.S.hitSparks, transform.position + new Vector3(dir * 0.45f, 0.3f, 0f));
            return;
        }
        base.TakeHit(dmg); // Сзади или без щита — обычный урон (HP, вспышка, смерть).
    }

    bool PlayerInFront()
    {
        if (Player == null)
            return true;
        return (Player.position.x - transform.position.x) * dir > 0f;
    }

    // Поворачивается к игроку. Если игрок за спиной — не сразу, а через turnTime.
    void FacePlayer()
    {
        if (Player == null)
            return;
        int want = Player.position.x > transform.position.x ? 1 : -1;
        if (want == dir)
        {
            behindSince = -1f;
            return;
        }
        if (behindSince < 0f)
            behindSince = Time.time;
        if (Time.time - behindSince >= S.turnTime)
        {
            dir = want;
            behindSince = -1f;
        }
    }

    void Patrol()
    {
        if (timer > 0f)
        {
            timer -= Time.fixedDeltaTime; // Ждём на краю.
            return;
        }

        // Нет маршрута (например, поставили префаб руками для теста): идём до стены или обрыва.
        if (waypoints == null || waypoints.Length == 0)
        {
            if (!Move(dir * S.patrolSpeed))
            {
                dir = -dir;
                timer = S.waitAtPoint;
            }
            return;
        }

        Vector2 target = waypoints[waypoint];
        float dx = target.x - rb.position.x;
        if (Mathf.Abs(dx) < 0.05f || !Move(Mathf.Sign(dx) * S.patrolSpeed))
        {
            waypoint = (waypoint + 1) % waypoints.Length; // Следующая точка по кругу.
            timer = S.waitAtPoint;
        }
        else
        {
            dir = dx > 0 ? 1 : -1;
        }
    }

    // Шаг по горизонтали. false — впереди стена или обрыв, дальше не идём (как у слизня).
    bool Move(float speed)
    {
        float step = speed * Time.fixedDeltaTime;
        int s = speed > 0 ? 1 : -1;
        Vector2 pos = rb.position;

        bool wallAhead = Physics2D.Raycast(pos, new Vector2(s, 0f), 0.55f, wallMask).collider != null;
        bool groundAhead = Physics2D.Raycast(pos + new Vector2(s * 0.5f, 0f), Vector2.down, 0.9f, wallMask).collider != null;
        if (wallAhead || !groundAhead)
            return false;

        rb.MovePosition(pos + new Vector2(step, 0f));
        moved = true;
        return true;
    }

    // Кадр спрайта по состоянию: щит впереди, щит опущен или удар.
    void UpdateSprite()
    {
        if (state == State.WindUp || state == State.Recover)
        {
            if (openSprite != null)
                sr.sprite = openSprite;
        }
        else if (state == State.Swing)
        {
            if (swingSprite != null)
                sr.sprite = swingSprite;
        }
        else if (walkFrames != null && walkFrames.Length > 0)
        {
            int f = moved ? (int)(Time.time / walkFrameTime) % walkFrames.Length : 0;
            sr.sprite = walkFrames[f];
        }
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        Gizmos.color = Color.cyan;
        if (waypoints != null)
            foreach (Vector2 p in waypoints)
                Gizmos.DrawWireCube(p, Vector3.one * 0.3f);

        // Синяя линия — сторона щита, красная — дальность удара.
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position, transform.position + new Vector3(dir * 0.6f, 0f, 0f));
        if (stats is ShieldbearerStats sb)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position + Vector3.up * 0.3f, transform.position + new Vector3(dir * sb.swingReach, 0.3f, 0f));
        }
    }
}
