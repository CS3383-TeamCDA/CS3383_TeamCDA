using UnityEngine;

namespace EscapeThe90s.WorldGen.Demo
{
    /// <summary>Owns the explicit save slot for the playable coordinate world.</summary>
    public sealed class TL2StateOwner
    {
        private const string SaveKey = "EscapeThe90s.TL2.LevelState.v1";

        public void Save(LevelStateMemento checkpoint)
        {
            PlayerPrefs.SetString(SaveKey, checkpoint.Encode());
            PlayerPrefs.Save();
        }

        public bool TryLoad(out LevelStateMemento checkpoint) =>
            LevelStateMemento.TryDecode(PlayerPrefs.GetString(SaveKey, string.Empty), out checkpoint);
    }
}
