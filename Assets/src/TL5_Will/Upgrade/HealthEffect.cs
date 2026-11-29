// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
using UnityEngine;
using EscapeThe90s.Contracts;

namespace EscapeThe90s.MetaProgression
{
    // Applies the Health upgrade to the player.
    public class HealthEffect : UpgradeEffect
    {
        // Only applies a bonus when the value is above zero. The receiver rounds health to an int.
        public override void Apply(float value, IPlayerPermanentUpgradeReceiver playerUpgrade)
        {
            if(value > 0)
                playerUpgrade.SetPermanentHealthBonus(value);
        }
    }
}