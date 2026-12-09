using System;
using System.Collections.Generic;
using UnityEngine;

// Неделя 14–15: локализация kk / ru / en. Ключ — английская строка, в таблице — перевод на kk и ru.
// Язык хранится в PlayerPrefs "lang" и переживает перезапуск игры.
public static class Loc
{
    public static readonly string[] Codes = { "en", "ru", "kk" };
    public static event Action Changed;

    const string PrefKey = "lang";
    static int lang = -1;

    public static int Lang
    {
        get
        {
            if (lang < 0)
            {
                string saved = PlayerPrefs.GetString(PrefKey, "");
                int i = Array.IndexOf(Codes, saved);
                lang = i >= 0 ? i : (Application.systemLanguage == SystemLanguage.Russian ? 1 : 0);
            }
            return lang;
        }
        set
        {
            lang = Mathf.Clamp(value, 0, Codes.Length - 1);
            PlayerPrefs.SetString(PrefKey, Codes[lang]);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    public static string T(string en)
    {
        if (string.IsNullOrEmpty(en) || Lang == 0)
            return en;
        return Table.TryGetValue(en, out var tr) ? tr[Lang - 1] : en;
    }

    public static string F(string en, params object[] args) => string.Format(T(en), args);

    // Билдер сцен вешает LocText только на строки из таблицы (динамические тексты переводит код).
    public static bool Has(string en) => !string.IsNullOrEmpty(en) && Table.ContainsKey(en);

    // { English, { Русский, Қазақша } }
    static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
    {
        { "PLAY", new[] { "ИГРАТЬ", "ОЙНАУ" } },
        { "SETTINGS", new[] { "НАСТРОЙКИ", "БАПТАУЛАР" } },
        { "QUIT", new[] { "ВЫХОД", "ШЫҒУ" } },
        { "RISE OF THE SLIME KING", new[] { "ВОССТАНИЕ КОРОЛЯ СЛИЗНЕЙ", "ШЫРЫШ ПАТШАНЫҢ ӨРЛЕУІ" } },
        { "COLLECT CRYSTALS - DEFEAT THE KING", new[] { "СОБЕРИ КРИСТАЛЛЫ - ПОБЕДИ КОРОЛЯ", "КРИСТАЛДАРДЫ ЖИНА - ПАТШАНЫ ЖЕҢ" } },
        { "BEST {0}", new[] { "РЕКОРД {0}", "РЕКОРД {0}" } },
        { "SCORE {0}", new[] { "ОЧКИ {0}", "ҰПАЙ {0}" } },
        { "SELECT LEVEL", new[] { "ВЫБОР УРОВНЯ", "ДЕҢГЕЙДІ ТАҢДА" } },
        { "LEVEL {0} - LOCKED", new[] { "УРОВЕНЬ {0} - ЗАКРЫТ", "{0}-ДЕҢГЕЙ - ЖАБЫҚ" } },
        { "LEVEL 1 - THE CRYPT", new[] { "УРОВЕНЬ 1 - СКЛЕП", "1-ДЕҢГЕЙ - САҒАНА" } },
        { "LEVEL 2 - DEEP HALLS", new[] { "УРОВЕНЬ 2 - ГЛУБОКИЕ ЗАЛЫ", "2-ДЕҢГЕЙ - ТЕРЕҢ ЗАЛДАР" } },
        { "SLIME KING", new[] { "КОРОЛЬ СЛИЗНЕЙ", "ШЫРЫШ ПАТША" } },
        { "MAIN MENU", new[] { "ГЛАВНОЕ МЕНЮ", "БАСТЫ МӘЗІР" } },
        { "BACK", new[] { "НАЗАД", "АРТҚА" } },
        { "MUSIC", new[] { "МУЗЫКА", "МУЗЫКА" } },
        { "SFX", new[] { "ЗВУКИ", "ДЫБЫСТАР" } },
        { "OFF", new[] { "ВЫКЛ", "ӨШІК" } },
        { "RESET PROGRESS", new[] { "СБРОСИТЬ ПРОГРЕСС", "ПРОГРЕСТІ ӨШІРУ" } },
        { "RESET ALL PROGRESS?", new[] { "СБРОСИТЬ ВЕСЬ ПРОГРЕСС?", "БАРЛЫҚ ПРОГРЕСТІ ӨШІРУ КЕРЕК ПЕ?" } },
        { "UNLOCKED LEVELS AND BEST SCORE WILL BE ERASED", new[] { "ОТКРЫТЫЕ УРОВНИ И РЕКОРД БУДУТ УДАЛЕНЫ", "АШЫЛҒАН ДЕҢГЕЙЛЕР МЕН РЕКОРД ӨШІРІЛЕДІ" } },
        { "YES", new[] { "ДА", "ИӘ" } },
        { "NO", new[] { "НЕТ", "ЖОҚ" } },
        { "PAUSED", new[] { "ПАУЗА", "ҮЗІЛІС" } },
        { "RESUME", new[] { "ПРОДОЛЖИТЬ", "ЖАЛҒАСТЫРУ" } },
        { "RESTART", new[] { "ЗАНОВО", "ҚАЙТА БАСТАУ" } },
        { "MENU", new[] { "МЕНЮ", "МӘЗІР" } },
        { "FX: ON", new[] { "ЭФФЕКТЫ: ВКЛ", "ЭФФЕКТТЕР: ҚОСУЛЫ" } },
        { "FX: OFF", new[] { "ЭФФЕКТЫ: ВЫКЛ", "ЭФФЕКТТЕР: ӨШІК" } },
        { "YOU WIN!", new[] { "ПОБЕДА!", "ЖЕҢІС!" } },
        { "THE SLIME KING IS DEFEATED", new[] { "КОРОЛЬ СЛИЗНЕЙ ПОВЕРЖЕН", "ШЫРЫШ ПАТША ЖЕҢІЛДІ" } },
        { "THANKS FOR PLAYING!", new[] { "СПАСИБО ЗА ИГРУ!", "ОЙНАҒАНЫҢЫЗҒА РАХМЕТ!" } },
        { "THE PORTAL IS OPEN!", new[] { "ПОРТАЛ ОТКРЫТ!", "ПОРТАЛ АШЫЛДЫ!" } },
        { "COLLECT {0} CRYSTALS!", new[] { "СОБЕРИ КРИСТАЛЛЫ: {0}!", "{0} КРИСТАЛЛ ЖИНА!" } },
        { "TIME {0}", new[] { "ВРЕМЯ {0}", "УАҚЫТ {0}" } },
        { "TIME'S UP!", new[] { "ВРЕМЯ ВЫШЛО!", "УАҚЫТ БІТТІ!" } },
        { "YOU DIED", new[] { "ТЫ ПОГИБ", "СЕН ҚАЗА ТАПТЫҢ" } },
        { "+1 LIFE (AD)", new[] { "+1 ЖИЗНЬ (РЕКЛАМА)", "+1 ӨМІР (ЖАРНАМА)" } },
        { "RETRY", new[] { "ЕЩЁ РАЗ", "ҚАЙТАЛАУ" } },
        { "LANGUAGE", new[] { "ЯЗЫК", "ТІЛ" } },
        { "PRIVACY POLICY", new[] { "ПОЛИТИКА КОНФИДЕНЦИАЛЬНОСТИ", "ҚҰПИЯЛЫЛЫҚ САЯСАТЫ" } },
        { "MOVE: JOYSTICK / A D", new[] { "ХОДЬБА: ДЖОЙСТИК / A D", "ЖҮРУ: ДЖОЙСТИК / A D" } },
        { "JUMP: GREEN / SPACE", new[] { "ПРЫЖОК: ЗЕЛЁНАЯ / ПРОБЕЛ", "СЕКІРУ: ЖАСЫЛ / ПРОБЕЛ" } },
        { "PITS = RESTART", new[] { "ЯМА = ЗАНОВО", "ШҰҢҚЫР = ҚАЙТА" } },
        { "FIRE: RED / X", new[] { "ОГОНЬ: КРАСНАЯ / X", "АТУ: ҚЫЗЫЛ / X" } },
        { "COLLECT 6 CRYSTALS", new[] { "СОБЕРИ 6 КРИСТАЛЛОВ", "6 КРИСТАЛЛ ЖИНА" } },
        { "RED LINE = ARROW!", new[] { "КРАСНАЯ ЛИНИЯ = СТРЕЛА!", "ҚЫЗЫЛ СЫЗЫҚ = ЖЕБЕ!" } },
        { "RIDE THE PLATFORM", new[] { "ПРОКАТИСЬ НА ПЛАТФОРМЕ", "ПЛАТФОРМАҒА МІН" } },
        { "WATCH THE CEILING!", new[] { "СЛЕДИ ЗА ПОТОЛКОМ!", "ТӨБЕГЕ ҚАРА!" } },
        { "THE KING AWAITS...", new[] { "КОРОЛЬ ЖДЁТ...", "ПАТША КҮТІП ТҰР..." } },
        { "PRIVACY OPTIONS", new[] { "НАСТРОЙКИ РЕКЛАМЫ", "ЖАРНАМА БАПТАУЛАРЫ" } },
    };
}
