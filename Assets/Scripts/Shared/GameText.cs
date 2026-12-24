using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

/// <summary>
/// Text of the match that code writes (prompts, missions, ready board, HUD), in the player's
/// language. Same idea as <see cref="MenuText"/>, on the "Game" table; what was already written has
/// to be written again on <see cref="MenuText.LanguageChanged"/>.
/// </summary>
public static class GameText
{
    private const string TABLE = "Game";

    // The HUD asks every frame while the crosshair rests on something. A key with no entry is kept too, as null.
    private static readonly Dictionary<string, string> Cache = new();
    private static Locale _cachedLocale;

    /// <summary>The entry in the current language.</summary>
    public static string Get(string key) => GetOr(key, key);

    /// <summary>The entry in the current language, with {0}, {1}... filled in.</summary>
    public static string Get(string key, params object[] arguments) => string.Format(Get(key), arguments);

    /// <summary>
    /// The entry in the current language, or <paramref name="fallback"/> when the table has no such
    /// key. For text authored on assets and prefabs, where a plain sentence works as well as a key.
    /// </summary>
    public static string GetOr(string key, string fallback)
    {
        if (string.IsNullOrEmpty(key)) return fallback;

        Locale locale = LocalizationSettings.SelectedLocale;

        if (locale != _cachedLocale)
        {
            Cache.Clear();
            _cachedLocale = locale;
        }

        if (!Cache.TryGetValue(key, out string text))
        {
            StringTableEntry entry = LocalizationSettings.StringDatabase.GetTableEntry(TABLE, key).Entry;
            text = entry?.LocalizedValue;
            Cache[key] = text;
        }

        return text ?? fallback;
    }

    // Domain reload may be off, so what is left over from the last play session is cleared by hand.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Cache.Clear();
        _cachedLocale = null;
    }
}
