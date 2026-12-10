using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Неделя 14–15: локализация kk / ru / en.
// Все строки — в одном файле Assets/Midterm/Resources/strings.csv: key,en,ru,kk.
// Ключ — английский текст (так названия уровней и таблички из LevelData работают без отдельных ключей).
// Нет ключа или пустая ячейка → возвращается сам ключ: игра не ломается, а пропуск сразу видно.
// Язык хранится в PlayerPrefs "lang" и переживает перезапуск игры.
public static class Loc
{
    public static readonly string[] Codes = { "en", "ru", "kk" };
    public static event Action Changed;

    const string PrefKey = "lang";
    const string FileName = "strings";   // Resources/strings.csv
    static int lang = -1;
    static Dictionary<string, string[]> table;

    public static int Lang
    {
        get
        {
            if (lang < 0)
            {
                string saved = PlayerPrefs.GetString(PrefKey, "");
                int i = Array.IndexOf(Codes, saved);
                lang = i >= 0 ? i : SystemDefault();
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

    public static void SetLanguage(string code)
    {
        int i = Array.IndexOf(Codes, code);
        if (i >= 0) Lang = i;
    }

    // Первый запуск: язык системы. В SystemLanguage нет казахского, поэтому смотрим ещё и культуру ("kk-KZ").
    static int SystemDefault()
    {
        string culture = "";
        try { culture = CultureInfo.CurrentCulture.Name; } catch (Exception) { }
        if (culture.StartsWith("kk", StringComparison.OrdinalIgnoreCase)) return 2;
        if (Application.systemLanguage == SystemLanguage.Russian || culture.StartsWith("ru", StringComparison.OrdinalIgnoreCase)) return 1;
        return 0;
    }

    public static string T(string key)
    {
        if (string.IsNullOrEmpty(key))
            return key;
        if (!Table.TryGetValue(key, out var row))
            return key;
        string s = row[Lang];
        return string.IsNullOrEmpty(s) ? key : s;
    }

    // То же, что T — под именем из плана команды (Loc.Get("PLAY")).
    public static string Get(string key) => T(key);

    public static string F(string key, params object[] args) => string.Format(T(key), args);

    // Билдер сцен вешает LocText только на строки из таблицы (динамические тексты переводит код).
    public static bool Has(string key) => !string.IsNullOrEmpty(key) && Table.ContainsKey(key);

    static Dictionary<string, string[]> Table
    {
        get
        {
            if (table == null) Load();
            return table;
        }
    }

    // Читается один раз. Колонки по заголовку: key, en, ru, kk (порядок можно менять).
    static void Load()
    {
        table = new Dictionary<string, string[]>();
        var asset = Resources.Load<TextAsset>(FileName);
        if (asset == null)
        {
            Debug.LogError("[Loc] Resources/" + FileName + ".csv not found — showing keys");
            return;
        }
        var lines = ParseCsv(asset.text);
        if (lines.Count == 0) return;
        var header = lines[0];
        int keyCol = header.IndexOf("key");
        var col = new int[Codes.Length];
        for (int c = 0; c < Codes.Length; c++) col[c] = header.IndexOf(Codes[c]);
        for (int r = 1; r < lines.Count; r++)
        {
            var cells = lines[r];
            if (keyCol < 0 || keyCol >= cells.Count || string.IsNullOrEmpty(cells[keyCol])) continue;
            var row = new string[Codes.Length];
            for (int c = 0; c < Codes.Length; c++)
                row[c] = col[c] >= 0 && col[c] < cells.Count ? cells[col[c]] : "";
            if (table.ContainsKey(cells[keyCol]))
                Debug.LogWarning("[Loc] duplicate key in strings.csv: " + cells[keyCol]);
            table[cells[keyCol]] = row;
        }
    }

    // Простой CSV: запятая — разделитель, поле в кавычках может содержать запятые и "" (кавычку).
    static List<List<string>> ParseCsv(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else cell.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == ',') { row.Add(cell.ToString()); cell.Clear(); }
            else if (ch == '\n' || ch == '\r')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(cell.ToString()); cell.Clear();
                if (row.Count > 1 || row[0].Length > 0) rows.Add(row);
                row = new List<string>();
            }
            else if (ch == '﻿') { }   // BOM из Excel
            else cell.Append(ch);
        }
        row.Add(cell.ToString());
        if (row.Count > 1 || row[0].Length > 0) rows.Add(row);
        return rows;
    }
}
