using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Missions
{
    /// <summary>
    /// Aviso do painel de missões (ex.: a instrução final de fuga). O texto vem de quem manda a
    /// mensagem (MainDoorEscape / EscapeDoorManager); título e ícone ficam no próprio prefab,
    /// para o aviso ter a mesma cara de um item de missão (MissionInstructions).
    /// </summary>
    public class MissionMessageUi : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI messageText;

        [Header("Opcional: mesmo visual do MissionInstructions")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private Image iconImage;

        [Tooltip("Chave (tabela \"Game\") do título mostrado acima do texto do aviso. Texto que não é chave aparece como está.")]
        [SerializeField] private string title;

        [Tooltip("Ícone mostrado ao lado do título.")]
        [SerializeField] private Sprite icon;

        private string _message;

        // A mensagem chega pela rede como chave: cada jogador lê no próprio idioma.
        public void Setup(string message)
        {
            _message = message;
            RefreshTexts();

            if (iconImage != null && icon != null) iconImage.sprite = icon;
        }

        private void OnEnable()
        {
            MenuText.LanguageChanged += RefreshTexts;
            RefreshTexts();
        }

        private void OnDisable() => MenuText.LanguageChanged -= RefreshTexts;

        private void RefreshTexts()
        {
            if (_message == null) return;

            messageText.text = GameText.GetOr(_message, _message);
            if (titleText != null) titleText.text = GameText.GetOr(title, title);
        }

    }
}
