using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// Text of the menus that code writes, in the player's language. Text that never changes sits on a
/// LocalizeStringEvent in the scene instead; both read the same table (Window > Asset Management >
/// Localization Tables).
/// </summary>
public static class MenuText
{
    private const string TABLE = "MenuAndOptions";

    /// <summary>The language changed: whatever was written with <see cref="Get"/> has to be written again.</summary>
    public static event Action LanguageChanged;

    /// <summary>The entry in the current language, with {0}, {1}... filled in.</summary>
    public static string Get(string key, params object[] arguments)
    {
        return LocalizationSettings.StringDatabase.GetLocalizedString(TABLE, key, arguments);
    }

    // Domain reload may be off, so what is left over from the last play session is cleared by hand.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => LanguageChanged = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Listen()
    {
        LocalizationSettings.SelectedLocaleChanged -= Localization_OnSelectedLocaleChanged;
        LocalizationSettings.SelectedLocaleChanged += Localization_OnSelectedLocaleChanged;
    }

    private static void Localization_OnSelectedLocaleChanged(Locale _) => LanguageChanged?.Invoke();
}
