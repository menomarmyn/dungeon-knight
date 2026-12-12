using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Интерфейс на Canvas: сердца, счётчик кристаллов, сообщения, полоска HP босса.
public class HUD : MonoBehaviour
{
    public static HUD Instance { get; private set; }

    public Image[] hearts;
    public Sprite heartFull;
    public Sprite heartEmpty;
    public GameObject crystalGroup;
    public TextMeshProUGUI crystalText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI messageText;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI timerText;   // Лимит времени уровня (LevelData.timeLimit).
    public GameObject bossGroup;
    public RectTransform bossFill;
    public string levelTitle = "LEVEL 1";
    public bool showCrystals = true; // На уровне босса счётчик не нужен.

    private Coroutine messageRoutine;
    private string timerValue;       // Последнее значение таймера — чтобы перевести «TIME» при смене языка.
    private bool timerHurry;
    private BossStats bossStats;     // Финал: порог и цвет 2-й фазы берём из SlimeKing.asset (чисел в коде нет).
    private bool bossPhase2Shown;
    private bool bossBarPulse;
    private Image bossFillImage;
    public float bossPulseSpeed = 3f;   // Как часто мигает полоска во 2-й фазе (UI, не баланс).

    void Awake()
    {
        Instance = this;
        if (bossGroup != null)
            bossGroup.SetActive(false);
        if (messageText != null)
            messageText.text = "";
        if (crystalGroup != null)
            crystalGroup.SetActive(showCrystals);
    }

    void Start()
    {
        GameScore.MarkLevelStart();
        SetScore(GameScore.Score);
        StartCoroutine(ShowTitle());
        Loc.Changed += OnLanguage;
    }

    void OnDestroy()
    {
        Loc.Changed -= OnLanguage;
    }

    // Язык сменили в паузе — счёт переписываем сразу.
    void OnLanguage()
    {
        SetScore(GameScore.Score);
        // Таймер обновляется раз в секунду из LevelLoader, а в паузе время стоит —
        // без этой строки «TIME» оставался на старом языке до конца паузы.
        if (timerValue != null)
            SetTimer(timerValue, timerHurry);
    }

    public void SetScore(int score)
    {
        if (scoreText != null)
            scoreText.text = Loc.F("SCORE {0}", score);
    }

    public void SetHearts(int hp, int maxHp)
    {
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].gameObject.SetActive(i < maxHp);
            hearts[i].sprite = i < hp ? heartFull : heartEmpty;
        }
    }

    // Пустая строка — таймер скрыт (уровень без лимита).
    public void SetTimer(string text, bool hurry = false)
    {
        if (timerText == null)
            return;
        timerValue = text;
        timerHurry = hurry;
        timerText.text = text.Length > 0 ? Loc.F("TIME {0}", text) : "";
        timerText.color = hurry ? new Color(1f, 0.45f, 0.45f) : Color.white;
    }

    public void SetCrystals(int have, int need)
    {
        if (crystalText == null)
            return;
        crystalText.text = need > 0 ? have + "/" + need : have.ToString();
        crystalText.color = need > 0 && have >= need ? new Color(0.65f, 1f, 0.55f) : Color.white;
    }

    // Полоска уже красная, поэтому просто покрасить её в phase2Tint почти не видно —
    // во 2-й фазе она пульсирует между обычным цветом и затемнённым phase2Tint.
    void LateUpdate()
    {
        if (!bossBarPulse || bossStats == null || bossFill == null)
            return;
        if (bossFillImage == null)
            bossFillImage = bossFill.GetComponent<Image>();
        if (bossFillImage == null)
            return;
        Color dark = bossStats.phase2Tint * 0.55f;
        dark.a = 1f;
        bossFillImage.color = Color.Lerp(Color.white, dark, Mathf.PingPong(Time.unscaledTime * bossPulseSpeed, 1f));
    }

    public void ShowBoss(int hp, int maxHp)
    {
        bossGroup.SetActive(true);
        if (crystalGroup != null)
            crystalGroup.SetActive(false);
        // Полоска: меняем правую границу (anchorMax.x) от 0 до 1.
        bossFill.anchorMax = new Vector2((float)hp / maxHp, 1f);

        // Финал (по просьбе Тамерлана, HUD — часть Омара): во 2-й фазе полоска окрашивается в тот же
        // phase2Tint, что и сам босс, а один раз всплывает надпись. Порог — тот же phase2At из ассета.
        if (bossStats == null)
        {
            var boss = FindAnyObjectByType<Boss>();
            if (boss != null)
                bossStats = boss.stats as BossStats;
        }
        if (bossStats == null)
            return;
        bool phase2 = hp > 0 && hp <= maxHp * bossStats.phase2At;
        bossBarPulse = phase2;
        if (bossFillImage == null)
            bossFillImage = bossFill.GetComponent<Image>();
        if (!phase2 && bossFillImage != null)
            bossFillImage.color = Color.white;
        if (phase2 && !bossPhase2Shown)
        {
            bossPhase2Shown = true;
            ShowMessage(Loc.T("THE KING IS ENRAGED!"), 2f);
        }
    }

    public void ShowMessage(string text, float seconds)
    {
        if (messageRoutine != null)
            StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text, seconds));
    }

    IEnumerator MessageRoutine(string text, float seconds)
    {
        messageText.text = text;
        yield return new WaitForSeconds(seconds);
        messageText.text = "";
    }

    // Название уровня появляется в начале и плавно исчезает.
    IEnumerator ShowTitle()
    {
        if (titleText == null)
            yield break;
        titleText.text = Loc.T(levelTitle);
        Color c = titleText.color;
        yield return new WaitForSeconds(1.8f);
        for (float t = 1f; t > 0f; t -= Time.deltaTime * 1.5f)
        {
            titleText.color = new Color(c.r, c.g, c.b, t);
            yield return null;
        }
        titleText.text = "";
    }
}
