// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
using UnityEngine;
using EscapeThe90s.Contracts;

namespace EscapeThe90s.MetaProgression
{
    // Applies the Attack upgrade to the player.
    public class AttackEffect : UpgradeEffect
    {

        // Only applies a bonus when the value is above zero (level 0 grants nothing).
        public override void Apply(float value, IPlayerPermanentUpgradeReceiver playerUpgrade)
        {
            if(value > 0)
                playerUpgrade.SetPermanentAttackBonus(value);
        }
    }
}