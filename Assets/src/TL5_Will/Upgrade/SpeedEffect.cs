// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
using UnityEngine;
using EscapeThe90s.Contracts;

namespace EscapeThe90s.MetaProgression
{
    // Applies the Speed upgrade to the player.
    public class SpeedEffect : UpgradeEffect
    {
        // Unused field; Apply uses its own parameter of the same name. Can be removed.
        private IPlayerPermanentUpgradeReceiver playerUpgrade;
        // Only applies a bonus when the value is above zero.
        public override void Apply(float value, IPlayerPermanentUpgradeReceiver playerUpgrade)
        {
            if(value > 0)
                playerUpgrade.SetPermanentSpeedBonus(value);
        }
    }
}