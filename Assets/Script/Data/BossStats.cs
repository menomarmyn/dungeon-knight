using UnityEngine;

// Баланс Короля слизней. Вторая фаза — когда HP ниже phase2At (доля от максимума).
[CreateAssetMenu(menuName = "Dungeon Knight/Boss Stats", fileName = "SlimeKing")]
public class BossStats : EnemyStats
{
    [Range(0f, 1f)] public float phase2At;
    public float introDelay;

    [Header("Flight")]
    public float moveTime;
    public float moveTimePhase2;
    public Vector2 hoverHeight;          // мин и макс высота над полом
    public Vector2 arenaMargin;          // отступ от левой и правой стены

    [Header("Fan of orbs")]
    public float fanWindUp;
    public int fanCount;
    public int fanCountPhase2;
    public float fanSpread;
    public float fanSpreadPhase2;
    public int fanWaves;
    public int fanWavesPhase2;
    public float fanWaveGap;
    public float pauseAfterFan;
    public float pauseAfterFanPhase2;

    [Header("Fire rain")]
    public int rainColumns;
    public int rainColumnsPhase2;
    public float rainWarnTime;
    public float rainWarnTimePhase2;
    public float pauseAfterRain;
    public float pauseAfterRainPhase2;

    // ---------- Финал (Tamerlan): видимый переход во 2-ю фазу ----------
    [Header("Phase 2 transition")]
    [Tooltip("Сколько секунд босс рычит, мигает и неуязвим при переходе во 2-ю фазу.")]
    public float phaseTransitionTime;
    [Tooltip("Цвет босса во 2-й фазе — чтобы фазу было видно.")]
    public Color phase2Tint;

    // ---------- Финал (Tamerlan): призыв слизней во 2-й фазе ----------
    [Header("Summon slimes (phase 2)")]
    [Tooltip("Сколько слизней призывает за один раз.")]
    public int summonCount;
    [Tooltip("Больше стольких живых призванных слизней на арене не бывает — иначе арена забьётся.")]
    public int summonMaxAlive;
    [Tooltip("За сколько секунд до появления показываем красную колонну «!» и звук.")]
    public float summonWarnTime;
    public float pauseAfterSummon;
}
