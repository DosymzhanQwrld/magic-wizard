using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Loc
{
    public static readonly string[] Languages = { "en", "ru", "kk" };

    public static event Action Changed;

    static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
    {
        { "play", new[] { "PLAY", "ИГРАТЬ", "ОЙНАУ" } },
        { "settings", new[] { "SETTINGS", "НАСТРОЙКИ", "БАПТАУЛАР" } },
        { "quit", new[] { "QUIT", "ВЫХОД", "ШЫҒУ" } },
        { "back", new[] { "BACK", "НАЗАД", "АРТҚА" } },
        { "select_level", new[] { "SELECT LEVEL", "ВЫБОР УРОВНЯ", "ДЕҢГЕЙДІ ТАҢДА" } },
        { "reset_progress", new[] { "RESET PROGRESS", "СБРОСИТЬ ПРОГРЕСС", "ПРОГРЕСТІ ТАЗАЛАУ" } },
        { "yes_reset", new[] { "YES, RESET", "ДА, СБРОСИТЬ", "ИӘ, ТАЗАЛАУ" } },
        { "no", new[] { "NO", "НЕТ", "ЖОҚ" } },
        { "reset_question", new[] {
            "RESET ALL PROGRESS?\n\n<size=60%>Unlocked levels and best scores will be deleted.</size>",
            "СБРОСИТЬ ВЕСЬ ПРОГРЕСС?\n\n<size=60%>Открытые уровни и рекорды будут удалены.</size>",
            "БАРЛЫҚ ПРОГРЕСТІ ТАЗАЛАЙМЫЗ БА?\n\n<size=60%>Ашылған деңгейлер мен рекордтар өшіріледі.</size>" } },
        { "fire", new[] { "FIRE", "ОГОНЬ", "ОТ" } },
        { "jump", new[] { "JUMP", "ПРЫЖОК", "СЕКІРУ" } },
        { "paused", new[] { "PAUSED", "ПАУЗА", "ҮЗІЛІС" } },
        { "resume", new[] { "RESUME", "ПРОДОЛЖИТЬ", "ЖАЛҒАСТЫРУ" } },
        { "restart", new[] { "RESTART", "ЗАНОВО", "ҚАЙТА БАСТАУ" } },
        { "menu", new[] { "MENU", "МЕНЮ", "МӘЗІР" } },
        { "level_complete", new[] { "LEVEL COMPLETE", "УРОВЕНЬ ПРОЙДЕН", "ДЕҢГЕЙ ӨТІЛДІ" } },
        { "score", new[] { "SCORE", "ОЧКИ", "ҰПАЙ" } },
        { "time", new[] { "TIME", "ВРЕМЯ", "УАҚЫТ" } },
        { "try", new[] { "TRY", "ПОПЫТКА", "ӘРЕКЕТ" } },
        { "tries", new[] { "Tries", "Попытки", "Әрекет" } },
        { "level", new[] { "LEVEL", "УРОВЕНЬ", "ДЕҢГЕЙ" } },
        { "complete", new[] { "COMPLETE", "ПРОЙДЕН", "ӨТІЛДІ" } },
        { "best", new[] { "BEST", "РЕКОРД", "РЕКОРД" } },
        { "best_score", new[] { "BEST SCORE", "РЕКОРД", "ҮЗДІК ҰПАЙ" } },
        { "locked", new[] { "LOCKED", "ЗАКРЫТ", "ЖАБЫҚ" } },
        { "music", new[] { "MUSIC", "МУЗЫКА", "МУЗЫКА" } },
        { "sound", new[] { "SOUND", "ЗВУК", "ДЫБЫС" } },
        { "off", new[] { "OFF", "ВЫКЛ", "ӨШІРУЛІ" } },
        { "save_file", new[] { "Save file:", "Файл сохранения:", "Сақтау файлы:" } },
        { "language", new[] { "LANGUAGE: ENGLISH", "ЯЗЫК: РУССКИЙ", "ТІЛ: ҚАЗАҚША" } },
        { "boss", new[] { "FLYING DEMON", "ЛЕТАЮЩИЙ ДЕМОН", "ҰШАТЫН ЖЫН" } },
        { "enraged", new[] { "ENRAGED", "В ЯРОСТИ", "ҚАҺАРЛЫ" } },
        { "you_died", new[] { "YOU DIED", "ВЫ ПОГИБЛИ", "СЕН ЖЕҢІЛДІҢ" } },
        { "revive_ad", new[] { "WATCH AD: REVIVE", "РЕКЛАМА: ОЖИТЬ", "ЖАРНАМА: ТІРІЛУ" } },
        { "retry", new[] { "RETRY", "ЗАНОВО", "ҚАЙТАЛАУ" } },
    };

    static readonly Dictionary<string, string> keyByEnglish = new Dictionary<string, string>();

    public static string Current
    {
        get
        {
            string saved = SaveSystem.Data.language;
            if (IsSupported(saved)) return saved;
            return Application.systemLanguage == SystemLanguage.Russian ? "ru" : "en";
        }
    }

    public static bool IsSupported(string code)
    {
        return Array.IndexOf(Languages, code) >= 0;
    }

    public static string Get(string key)
    {
        if (!table.TryGetValue(key, out string[] texts)) return key;
        int i = Array.IndexOf(Languages, Current);
        return texts[Mathf.Max(0, i)];
    }

    public static void Next()
    {
        int i = Array.IndexOf(Languages, Current);
        SaveSystem.SetLanguage(Languages[(i + 1) % Languages.Length]);
        Changed?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        keyByEnglish.Clear();
        foreach (var pair in table) keyByEnglish[pair.Value[0]] = pair.Key;
        SceneManager.sceneLoaded += (scene, mode) => TagSceneTexts();
    }

    static void TagSceneTexts()
    {
        foreach (TMP_Text text in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text.GetComponent<LocalizedText>() != null) continue;
            string key = FindKey(text.text);
            if (key != null) text.gameObject.AddComponent<LocalizedText>().Key = key;
        }
    }

    static string FindKey(string english)
    {
        if (string.IsNullOrEmpty(english)) return null;
        string trimmed = english.Trim();
        if (keyByEnglish.TryGetValue(trimmed, out string key)) return key;
        if (trimmed.StartsWith("RESET ALL PROGRESS?")) return "reset_question";
        return null;
    }
}
