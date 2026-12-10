using TMPro;
using UnityEngine;

// Вешается на статичный текст (кнопки, заголовки). source — английский ключ.
// При смене языка (Loc.Changed) текст переводится заново.
[RequireComponent(typeof(TMP_Text))]
public class LocText : MonoBehaviour
{
    [TextArea] public string source;

    TMP_Text label;

    void OnEnable()
    {
        Loc.Changed += Apply;
        Apply();
    }

    void OnDisable()
    {
        Loc.Changed -= Apply;
    }

    void Apply()
    {
        if (label == null) label = GetComponent<TMP_Text>();
        if (!string.IsNullOrEmpty(source))
            label.text = Loc.T(source);
    }
}
