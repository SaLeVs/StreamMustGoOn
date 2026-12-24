using UnityEngine.Localization.Settings;

namespace Tutorial
{
    /// <summary>
    /// Os textos do tutorial no idioma do jogador, da tabela "Tutorial" (Window > Asset Management >
    /// Localization Tables). O que não muda (placas e marcas de chão) usa LocalizeStringEvent na cena.
    /// A troca de idioma no meio do tutorial avisa por <see cref="MenuText.LanguageChanged"/>.
    /// </summary>
    public static class TutorialText
    {
        public const string Table = "Tutorial";

        /// <summary>
        /// A entrada no idioma atual. {run}, {interact}... viram a tecla de verdade
        /// (<see cref="TutorialKeys.Fill"/>); {0}, {1}... são os <paramref name="arguments"/>.
        /// </summary>
        public static string Get(string key, params object[] arguments)
        {
            string text = TutorialKeys.Fill(LocalizationSettings.StringDatabase.GetLocalizedString(Table, key));

            return arguments == null || arguments.Length == 0 ? text : string.Format(text, arguments);
        }
    }
}
