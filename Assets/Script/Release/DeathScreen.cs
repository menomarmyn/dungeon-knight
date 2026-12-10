using UnityEngine;
using UnityEngine.SceneManagement;

// Экран смерти: «+1 LIFE (AD)» (rewarded, игрок выбирает сам) или «RETRY».
// Кнопка рекламы видна, только если реклама загружена, и только один раз за попытку уровня.
public class DeathScreen : MonoBehaviour
{
    public static DeathScreen Instance { get; private set; }

    public GameObject panel;
    public GameObject reviveButton;
    public AudioClip clickClip;

    Health player;
    bool revivedThisAttempt;

    void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Ads.StateChanged -= RefreshRevive;
    }

    public void Show(Health h)
    {
        player = h;
        panel.SetActive(true);
        Time.timeScale = 0f;
        Ads.StateChanged += RefreshRevive;
        RefreshRevive();
    }

    void RefreshRevive()
    {
        if (reviveButton != null)
            reviveButton.SetActive(!revivedThisAttempt && Ads.Instance != null && Ads.Instance.RewardReady);
    }

    public void WatchAdForLife()
    {
        GameAudio.PlayUI(clickClip);
        if (Ads.Instance == null || !Ads.Instance.RewardReady) return;
        // Награда — только в колбэке «досмотрел». Закрыл рекламу раньше — остаёмся на экране смерти.
        Ads.Instance.ShowRewarded(() =>
        {
            revivedThisAttempt = true;
            Close();
            if (player != null) player.Revive();
        });
    }

    public void Retry()
    {
        GameAudio.PlayUI(clickClip);
        Close();
        GameScore.ResetToLevelStart();   // Очки за неудачную попытку не сохраняются.
        SceneFader.Load(SceneManager.GetActiveScene().name);
    }

    void Close()
    {
        Ads.StateChanged -= RefreshRevive;
        panel.SetActive(false);
        Time.timeScale = 1f;
    }
}
