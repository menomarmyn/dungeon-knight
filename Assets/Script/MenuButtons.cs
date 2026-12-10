using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Кнопки главного меню и экрана победы (подключены к Button.onClick).
// Неделя 11: выбор уровня (замки из save.json), рекорд, сброс прогресса с подтверждением.
public class MenuButtons : MonoBehaviour
{
    public AudioClip clickClip;
    public AudioClip startClip;                 // Звук при открытии сцены (например, фанфары победы).
    public TMPro.TextMeshProUGUI scoreText;     // На экране победы — итоговый счёт.
    public TMPro.TextMeshProUGUI bestText;      // Рекорд из save.json.
    public GameObject settingsPanel;            // Окно Settings: ползунки Music и SFX, сброс прогресса.

    [Header("Level select")]
    public GameObject levelSelectPanel;
    public Button[] levelButtons;               // Из сцены берётся только первая кнопка — как шаблон.
    public TMPro.TextMeshProUGUI[] levelLabels;
    // Финал: кнопки создаются из LevelCatalog при открытии окна. Это место в окне под список
    // (центр по Y и высота в единицах Canvas 1920×1080) — разметка, не баланс.
    public float levelListCenterY = 12f;
    public float levelListHeight = 470f;
    public float levelListSpacing = 14f;

    Button[] builtButtons;
    TMPro.TextMeshProUGUI[] builtLabels;

    [Header("Reset progress")]
    public GameObject confirmPanel;             // «RESET ALL PROGRESS?» YES / NO

    void Start()
    {
        Time.timeScale = 1f;
        GameAudio.Play(startClip, 1f, false); // Мелодию не сдвигаем по pitch.

        // Экран победы: финальный счёт идёт в рекорд и сразу на диск.
        if (scoreText != null)
        {
            SaveSystem.ReportScore(GameScore.Score);
            SaveSystem.Save();
            SetText(scoreText, Loc.F("SCORE {0}", GameScore.Score));
        }
        ShowBest();
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (confirmPanel != null) confirmPanel.SetActive(false);
        Loc.Changed += OnLanguage;
    }

    void OnDestroy()
    {
        Loc.Changed -= OnLanguage;
    }

    // Неделя 14–15: язык сменили в Settings — переписываем тексты, которые собираем в коде.
    void OnLanguage()
    {
        if (scoreText != null)
            SetText(scoreText, Loc.F("SCORE {0}", GameScore.Score));
        ShowBest();
        if (levelSelectPanel != null && levelSelectPanel.activeSelf)
            RefreshLevels();
    }

    // У текста в сцене есть тень — копия с именем «<имя>_Shadow» под ним. Тень статичная (с английским
    // «BEST 0»), поэтому меняем её вместе с основным текстом, иначе под «РЕКОРД 0» просвечивает «BEST 0».
    static void SetText(TMPro.TextMeshProUGUI label, string value)
    {
        label.text = value;
        Transform shadow = label.transform.parent != null ? label.transform.parent.Find(label.name + "_Shadow") : null;
        if (shadow != null && shadow.TryGetComponent(out TMPro.TMP_Text shadowText))
            shadowText.text = value;
    }

    void ShowBest()
    {
        if (bestText != null)
            SetText(bestText, Loc.F("BEST {0}", SaveSystem.Data.bestScore));
    }

    // --- выбор уровня
    public void Play()
    {
        GameAudio.PlayUI(clickClip);
        RefreshLevels();
        levelSelectPanel.SetActive(true);
    }

    public void CloseLevelSelect()
    {
        GameAudio.PlayUI(clickClip);
        levelSelectPanel.SetActive(false);
    }

    // Кнопки уровней строятся из LevelCatalog: новый уровень в каталоге сам появляется в меню,
    // сцену и MidtermBuilder трогать не нужно. Шаблон — первая кнопка, которую создал билдер.
    void BuildLevelButtons()
    {
        LevelData[] levels = LevelCatalog.Instance.levels;
        if (builtButtons != null && builtButtons.Length == levels.Length)
            return;
        if (levelButtons == null || levelButtons.Length == 0 || levelButtons[0] == null)
        {
            Debug.LogError("[Menu] Level select has no template button");
            return;
        }

        Button template = levelButtons[0];
        RectTransform window = (RectTransform)template.transform.parent;

        // Контейнер со списком: VerticalLayoutGroup сам раскладывает и делит высоту на все уровни.
        var list = new GameObject("LevelList", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
        list.SetParent(window, false);
        list.anchorMin = list.anchorMax = new Vector2(0.5f, 0.5f);
        list.anchoredPosition = new Vector2(0f, levelListCenterY);
        list.sizeDelta = new Vector2(((RectTransform)template.transform).sizeDelta.x, levelListHeight);
        var layout = list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = levelListSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // Высота кнопки: как у шаблона, но чтобы все уровни влезли в окно.
        float templateHeight = ((RectTransform)template.transform).sizeDelta.y;
        float fit = (levelListHeight - levelListSpacing * (levels.Length - 1)) / Mathf.Max(1, levels.Length);
        float height = Mathf.Min(templateHeight, fit);

        builtButtons = new Button[levels.Length];
        builtLabels = new TMPro.TextMeshProUGUI[levels.Length];
        for (int i = 0; i < levels.Length; i++)
        {
            Button b = Instantiate(template, list);
            b.name = "Level" + (i + 1) + "Button";
            b.gameObject.SetActive(true);
            // У шаблона в сцене сохранён вызов SelectLevel(0) — в копиях его выключаем и вешаем свой индекс.
            for (int k = 0; k < b.onClick.GetPersistentEventCount(); k++)
                b.onClick.SetPersistentListenerState(k, UnityEventCallState.Off);
            int index = i;
            b.onClick.AddListener(() => SelectLevel(index));
            var le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            builtButtons[i] = b;
            builtLabels[i] = b.transform.Find("Label").GetComponent<TMPro.TextMeshProUGUI>();
            // Текст кнопки собирает код (название или «закрыт») — статичный LocText шаблона его бы перетёр.
            var staticText = builtLabels[i].GetComponent<LocText>();
            if (staticText != null) { staticText.enabled = false; Destroy(staticText); }
        }

        // Старые кнопки из сцены больше не нужны (шаблон просто прячем).
        foreach (Button old in levelButtons)
            if (old != null) old.gameObject.SetActive(false);
    }

    // Закрытые уровни — серые и не нажимаются; пройденные — зелёные.
    void RefreshLevels()
    {
        BuildLevelButtons();
        if (builtButtons == null)
            return;
        LevelData[] levels = LevelCatalog.Instance.levels;
        for (int i = 0; i < builtButtons.Length; i++)
        {
            int number = i + 1;
            bool open = SaveSystem.IsUnlocked(number);
            builtButtons[i].interactable = open;
            builtLabels[i].text = open ? Loc.T(levels[i].title) : Loc.F("LEVEL {0} - LOCKED", number);
            builtLabels[i].color = !open ? new Color(0.55f, 0.55f, 0.6f)
                : SaveSystem.IsCompleted(number) ? new Color(0.6f, 1f, 0.5f) : Color.white;
        }
    }

    public void SelectLevel(int index)
    {
        if (!SaveSystem.IsUnlocked(index + 1))
            return;
        GameAudio.PlayUI(clickClip);
        GameSession.StartLevel(index);
    }

    // --- настройки
    public void OpenSettings()
    {
        GameAudio.PlayUI(clickClip);
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        GameAudio.PlayUI(clickClip);
        settingsPanel.SetActive(false); // VolumeSlider.OnDisable -> save.json.
    }

    // --- сброс прогресса: сначала спрашиваем
    public void AskReset()
    {
        GameAudio.PlayUI(clickClip);
        confirmPanel.SetActive(true);
    }

    public void ConfirmReset()
    {
        GameAudio.PlayUI(clickClip);
        SaveSystem.ResetProgress();
        confirmPanel.SetActive(false);
        ShowBest();
        Debug.Log("[Save] Progress reset");
    }

    public void CancelReset()
    {
        GameAudio.PlayUI(clickClip);
        confirmPanel.SetActive(false);
    }

    public void BackToMenu()
    {
        GameAudio.PlayUI(clickClip);
        SceneFader.Load(GameSession.MenuScene);
    }

    public void Quit()
    {
        GameAudio.PlayUI(clickClip);
        SaveSystem.Save();
        Debug.Log("Quit");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
