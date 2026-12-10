using UnityEngine;

// Кнопки в Settings: «Privacy policy» (страница на GitHub Pages) и «Privacy options» (форма UMP).
// Вторая видна только когда Google говорит, что она нужна (игрок из EEA / UK / Швейцарии).
public class PrivacyButtons : MonoBehaviour
{
    public AudioClip clickClip;
    public GameObject optionsButton;
    public RectTransform policyButton;   // Если «Privacy options» не нужна — «Privacy policy» встаёт по центру.

    void OnEnable()
    {
        Ads.StateChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Ads.StateChanged -= Refresh;
    }

    void Refresh()
    {
        bool options = Ads.Instance != null && Ads.Instance.PrivacyOptionsRequired;
        if (optionsButton != null)
            optionsButton.SetActive(options);
        if (policyButton != null)
            policyButton.anchoredPosition = new Vector2(options ? -260f : 0f, policyButton.anchoredPosition.y);
    }

    public void OpenPolicy()
    {
        GameAudio.PlayUI(clickClip);
        Ads.OpenPrivacyPolicy();
    }

    public void OpenOptions()
    {
        GameAudio.PlayUI(clickClip);
        if (Ads.Instance != null) Ads.Instance.ShowPrivacyOptions();
    }
}
