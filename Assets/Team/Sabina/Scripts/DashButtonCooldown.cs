using UnityEngine;
using UnityEngine.UI;

// Финал (Sabina): тёмный круг на кнопке DASH показывает перезарядку рывка.
// Висит на DashButton в префабе HUD. Сам находит героя по тегу Player.

public class DashButtonCooldown : MonoBehaviour
{
    public Image overlay; // Дочерняя картинка CooldownOverlay (Image Type = Filled).

    private Player2D player;

    void Update()
    {
        if (overlay == null)
            return;

        // Герой появляется, когда LevelLoader строит уровень, поэтому ищем
        // его, пока не найдём.
        if (player == null)
        {
            GameObject go = GameObject.FindWithTag("Player");

            if (go != null)
                player = go.GetComponent<Player2D>();

            if (player == null)
                return;
        }

        // DashReady01: 1 = готов (круга нет), 0 = только что потрачен (круг полный).
        overlay.fillAmount = 1f - player.DashReady01;
    }
}