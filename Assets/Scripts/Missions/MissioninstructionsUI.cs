using ScriptableObjects;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissioninstructionsUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI instructionsText;
    [SerializeField] private Image missionImage;

    private MissionSO _mission;

    public void Setup(MissionSO mission)
    {
        _mission = mission;
        missionImage.sprite = mission.missionImage;
        RefreshTexts();
    }

    private void OnEnable()
    {
        MenuText.LanguageChanged += RefreshTexts;
        RefreshTexts();
    }

    private void OnDisable() => MenuText.LanguageChanged -= RefreshTexts;

    private void RefreshTexts()
    {
        if (_mission == null) return;

        titleText.text = _mission.LocalizedName;
        instructionsText.text = _mission.LocalizedInstructions;
    }
    
}
