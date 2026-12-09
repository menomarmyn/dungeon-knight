using UnityEngine;

// Кнопки EN / RU / KZ в окне Settings. Номер: 0 = en, 1 = ru, 2 = kk (как в Loc.Codes).
public class LanguageButtons : MonoBehaviour
{
    public AudioClip clickClip;
    public UnityEngine.UI.Image[] marks;   // Подсветка выбранного языка.

    void OnEnable()
    {
        Loc.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Loc.Changed -= Refresh;
    }

    public void SetLanguage(int index)
    {
        GameAudio.PlayUI(clickClip);
        Loc.Lang = index;
    }

    void Refresh()
    {
        if (marks == null) return;
        for (int i = 0; i < marks.Length; i++)
            if (marks[i] != null)
                marks[i].color = i == Loc.Lang ? new Color(1f, 0.85f, 0.4f) : new Color(0.75f, 0.75f, 0.8f);
    }
}
