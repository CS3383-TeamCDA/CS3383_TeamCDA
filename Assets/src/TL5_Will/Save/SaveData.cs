// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
namespace EscapeThe90s.MetaProgression
{
    // Memento: a plain snapshot of the player's progress. Serialized to JSON by SaveSystem (JsonUtility),
    // so it must stay [Serializable] with public fields.
    [System.Serializable]
    public class SaveData
    {
        public int currency;          // meta currency balance
        public int[] upgradeLevels;   // level per upgrade, indexed by (int)UpgradeType
    }
}