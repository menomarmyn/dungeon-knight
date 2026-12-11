using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Босс «Король слизней». Наследуется от Enemy.
// Цикл: перелёт -> веер сфер -> пауза -> огненный дождь с предупреждением -> пауза.
// Ниже phase2At HP — вторая фаза: атакует чаще, веер шире, колонн огня больше.
// Финал (Tamerlan): переход во 2-ю фазу видно — босс останавливается, рычит, мигает, неуязвим
// phaseTransitionTime секунд и потом остаётся красноватым (phase2Tint).
// Во 2-й фазе в цикле есть ещё шаг — призыв слизней с предупреждением (SummonAttack).
// Все числа атак — в ассете SlimeKing.asset (BossStats).
public class Boss : Enemy
{
    [Header("Attacks")]
    public EnemyProjectile orbPrefab;      // Сфера для веера.
    public EnemyProjectile fireballPrefab; // Огненный шар для дождя.
    public GameObject warningPrefab;       // Красная колонна и «!».
    public SlimeEnemy summonPrefab;        // Финал (Tamerlan): слизень для призыва во 2-й фазе.
    public AudioClip shotClip;
    public AudioClip warningClip;
    public AudioClip roarClip;

    [Header("Arena")]
    public float arenaLeft = 2f;
    public float arenaRight = 34f;
    public float floorY = 2f;
    public float ceilingY = 14f;

    private int maxHp;
    private Transform hero; // Своё имя: в базовом Enemy уже есть приватное поле player.
    private Animator anim;

    // Финал (Tamerlan): переход во 2-ю фазу.
    private Coroutine brain;             // Текущий цикл атак — чтобы остановить его на время перехода.
    private bool phase2Started;          // Переход уже был (делаем один раз).
    private bool transitioning;          // Идёт переход: босс неуязвим.
    private readonly List<GameObject> activeWarnings = new List<GameObject>(); // Колонны «!» на экране.
    private readonly List<SlimeEnemy> summoned = new List<SlimeEnemy>();       // Призванные слизни.

    BossStats S => (BossStats)stats;
    bool Phase2 => hp <= maxHp * S.phase2At;

    protected override void Awake()
    {
        base.Awake();
        anim = GetComponent<Animator>();
        maxHp = stats.maxHp;
    }

    IEnumerator Start()
    {
        hero = GameObject.FindGameObjectWithTag("Player").transform;
        if (HUD.Instance != null)
            HUD.Instance.ShowBoss(hp, maxHp);

        // Вступление: рык и небольшая пауза, чтобы игрок осмотрелся.
        yield return new WaitForSeconds(S.introDelay);
        GameAudio.Play(roarClip);
        Juice.Shake(Juice.S.shakeBossRoar);
        yield return new WaitForSeconds(S.introDelay);
        brain = StartCoroutine(Brain());
    }

    IEnumerator Brain()
    {
        while (!dead)
        {
            yield return MoveTo(RandomSpot(), S.moveTime);
            yield return FanAttack();
            yield return new WaitForSeconds(Phase2 ? S.pauseAfterFanPhase2 : S.pauseAfterFan); // Окно, чтобы подойти и стрелять.

            yield return RainAttack();
            yield return new WaitForSeconds(Phase2 ? S.pauseAfterRainPhase2 : S.pauseAfterRain);

            if (Phase2)
            {
                yield return SummonAttack();   // Финал: призыв слизней (только во 2-й фазе).
                yield return MoveTo(RandomSpot(), S.moveTimePhase2);
                yield return FanAttack();
                yield return new WaitForSeconds(S.pauseAfterFanPhase2);
            }
        }
    }

    Vector2 RandomSpot()
    {
        float x = Random.Range(arenaLeft + S.arenaMargin.x, arenaRight - S.arenaMargin.y);
        float y = floorY + Random.Range(S.hoverHeight.x, S.hoverHeight.y);
        return new Vector2(x, y);
    }

    // Плавный перелёт в точку (SmoothStep).
    IEnumerator MoveTo(Vector2 target, float time)
    {
        Vector2 start = rb.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            rb.MovePosition(Vector2.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t)));
            sr.flipX = hero.position.x > transform.position.x;
            yield return null;
        }
        rb.MovePosition(target);
    }

    // Веер сфер в сторону героя (Instantiate по кругу с шагом угла).
    IEnumerator FanAttack()
    {
        anim.SetTrigger("Attack");
        GameAudio.Play(windUpClip, 0.8f);         // Звук замаха: слышно до того, как полетят сферы.
        yield return new WaitForSeconds(S.fanWindUp); // Замах: атаку видно и слышно заранее.

        int count = Phase2 ? S.fanCountPhase2 : S.fanCount;
        float spread = Phase2 ? S.fanSpreadPhase2 : S.fanSpread;
        int waves = Phase2 ? S.fanWavesPhase2 : S.fanWaves;

        for (int w = 0; w < waves; w++)
        {
            Vector2 toPlayer = (Vector2)hero.position + Vector2.up * 0.6f - (Vector2)transform.position;
            float baseAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                float a = baseAngle - spread / 2f + spread * i / (count - 1);
                Pool.Spawn(orbPrefab, transform.position, Quaternion.Euler(0f, 0f, a));
            }
            GameAudio.Play(shotClip);
            yield return new WaitForSeconds(S.fanWaveGap);
        }
    }

    // Огненный дождь: сначала красные колонны «!», потом падают шары.
    IEnumerator RainAttack()
    {
        int columns = Phase2 ? S.rainColumnsPhase2 : S.rainColumns;
        float[] xs = new float[columns];
        xs[0] = hero.position.x; // Одна колонна всегда над героем.
        for (int i = 1; i < columns; i++)
            xs[i] = Random.Range(arenaLeft + 1f, arenaRight - 1f);

        GameObject[] warnings = new GameObject[columns];
        for (int i = 0; i < columns; i++)
        {
            warnings[i] = Instantiate(warningPrefab, new Vector3(xs[i], floorY, 0f), Quaternion.identity);
            activeWarnings.Add(warnings[i]); // Если атаку прервёт переход фазы — колонны уберём.
        }
        GameAudio.Play(warningClip);

        yield return new WaitForSeconds(Phase2 ? S.rainWarnTimePhase2 : S.rainWarnTime); // Время, чтобы уйти.

        for (int i = 0; i < columns; i++)
        {
            activeWarnings.Remove(warnings[i]);
            Destroy(warnings[i]);
            // Поворот -90°: transform.right смотрит вниз, снаряд летит вниз.
            Pool.Spawn(fireballPrefab, new Vector3(xs[i], ceilingY, 0f), Quaternion.Euler(0f, 0f, -90f));
            Pool.Spawn(fireballPrefab, new Vector3(xs[i], ceilingY - 1.5f, 0f), Quaternion.Euler(0f, 0f, -90f));
        }
        GameAudio.Play(shotClip);
    }

    // Финал (Tamerlan): призыв слизней. Сначала предупреждение на местах появления, потом слизни.
    IEnumerator SummonAttack()
    {
        summoned.RemoveAll(s => s == null);                         // Убитые слизни уже не считаются.
        int n = Mathf.Min(S.summonCount, S.summonMaxAlive - summoned.Count);
        if (n <= 0 || summonPrefab == null)
            yield break;                                            // Арена и так полна — шаг пропускаем.

        anim.SetTrigger("Attack");
        GameAudio.Play(roarClip, 0.7f);

        // Места появления: по очереди у левого и правого края арены, на полу.
        Vector3[] spots = new Vector3[n];
        GameObject[] warnings = new GameObject[n];
        for (int i = 0; i < n; i++)
        {
            float edge = 1.5f + (i / 2) * 1.5f;
            float x = i % 2 == 0 ? arenaLeft + edge : arenaRight - edge;
            spots[i] = new Vector3(x, floorY + 0.44f, 0f);          // Та же высота, что у слизня на карте.
            warnings[i] = Instantiate(warningPrefab, new Vector3(x, floorY, 0f), Quaternion.identity);
            activeWarnings.Add(warnings[i]);
        }
        GameAudio.Play(warningClip);

        yield return new WaitForSeconds(S.summonWarnTime);          // Время отойти от мест появления.

        for (int i = 0; i < n; i++)
        {
            activeWarnings.Remove(warnings[i]);
            Destroy(warnings[i]);
            if (deathFx != null)
                Instantiate(deathFx, spots[i], Quaternion.identity); // Облачко — слизень «выпрыгнул».
            SlimeEnemy s = Instantiate(summonPrefab, spots[i], Quaternion.identity);
            // Маршрут патруля — весь пол арены.
            s.waypoints = new[] { new Vector2(arenaLeft + 1.5f, spots[i].y), new Vector2(arenaRight - 1.5f, spots[i].y) };
            summoned.Add(s);
        }
        yield return new WaitForSeconds(S.pauseAfterSummon);
    }

    public override void TakeHit(int dmg)
    {
        if (transitioning)
            return; // Во время перехода фазы босс неуязвим.
        base.TakeHit(dmg);
        Juice.Shake(Juice.S.shakeBossHit); // Каждое попадание по боссу — лёгкая тряска (без hit stop: стреляем часто).
        if (HUD.Instance != null)
            HUD.Instance.ShowBoss(Mathf.Max(hp, 0), maxHp);

        // Финал (Tamerlan): первый раз опустились ниже phase2At — показываем переход.
        if (!dead && !phase2Started && Phase2)
        {
            phase2Started = true;
            StartCoroutine(PhaseTransition());
        }
    }

    // Переход во 2-ю фазу: стоп, рык, тряска, мигание и неуязвимость, потом красноватый цвет.
    IEnumerator PhaseTransition()
    {
        transitioning = true;
        if (brain != null)
            StopCoroutine(brain);           // Прерываем текущую атаку.
        ClearWarnings();                    // Колонны «!» прерванного огненного дождя убираем.

        GameAudio.Play(roarClip);
        Juice.Shake(Juice.S.shakeBossRoar);

        float end = Time.time + S.phaseTransitionTime;
        while (Time.time < end)
        {
            sr.color = Mathf.Repeat(Time.time, 0.16f) < 0.08f ? Color.white : S.phase2Tint;
            yield return null;
        }
        sr.color = S.phase2Tint;            // Дальше остаётся красноватым — видно, что фаза другая.

        transitioning = false;
        brain = StartCoroutine(Brain());    // Новый цикл — уже с атаками 2-й фазы.
    }

    void ClearWarnings()
    {
        foreach (GameObject w in activeWarnings)
            if (w != null)
                Destroy(w);
        activeWarnings.Clear();
    }

    // Босс не исчезает сразу: проигрываем смерть и переходим на экран победы.
    protected override void Die()
    {
        dead = true;
        GameScore.Add(stats.scoreValue);
        Juice.Stop(Juice.S.hitStopKill);
        StopAllCoroutines();
        StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        // Убираем все снаряды босса и колонны предупреждений.
        foreach (EnemyProjectile p in FindObjectsByType<EnemyProjectile>())
            Pool.Despawn(p.gameObject);
        ClearWarnings();

        // Призванные слизни исчезают вместе с боссом (без очков — они не убиты игроком).
        foreach (SlimeEnemy s in summoned)
            if (s != null)
            {
                Juice.Burst(Juice.S.enemyDeath, s.transform.position);
                Destroy(s.gameObject);
            }
        summoned.Clear();

        GameAudio.Play(roarClip);
        Juice.Shake(Juice.S.shakeBossDeath);
        Vector3 startScale = transform.localScale;
        for (int i = 0; i < 10; i++)
        {
            if (deathFx != null)
                Instantiate(deathFx, transform.position + (Vector3)Random.insideUnitCircle * 1.5f, Quaternion.identity);
            Juice.Burst(Juice.S.enemyDeath, transform.position + (Vector3)Random.insideUnitCircle * 1.5f);
            sr.color = i % 2 == 0 ? Color.white : new Color(1f, 0.4f, 0.4f);
            transform.localScale = startScale * (1f - i * 0.08f);
            GameAudio.Play(dieClip, 0.6f);
            yield return new WaitForSeconds(0.15f);
        }
        sr.enabled = false;
        yield return new WaitForSeconds(0.8f);
        GameSession.CompleteLevel(); // Сохраняем прогресс и рекорд, дальше — экран победы.
    }
}
