using Enums;
using UnityEngine;

namespace ScriptableObjects
{
    [CreateAssetMenu(fileName = "New Mission", menuName = "ScriptableObjects/Game/Mission")]
    public class MissionSO : ScriptableObject
    {
        public int missionID;
        
        [Tooltip("Start of this mission's keys in the \"Game\" localization table: MissionBox reads " +
                 "MissionBoxName and MissionBoxHint. Empty shows the texts below as they are.")]
        public string textKey;
        public string missionName;
        public string instructions;
        public Sprite missionImage;
        
        public MissionObjectiveType objectiveType;
        public RoomDataSO requiredRoom;

        /// <summary><see cref="missionName"/> in the player's language.</summary>
        public string LocalizedName => string.IsNullOrEmpty(textKey) ? missionName : GameText.GetOr(textKey + "Name", missionName);

        /// <summary><see cref="instructions"/> in the player's language.</summary>
        public string LocalizedInstructions => string.IsNullOrEmpty(textKey) ? instructions : GameText.GetOr(textKey + "Hint", instructions);
    }
}