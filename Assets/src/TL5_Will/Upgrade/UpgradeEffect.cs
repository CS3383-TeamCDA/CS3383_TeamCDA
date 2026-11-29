// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
using UnityEngine;
using EscapeThe90s.Contracts;

namespace EscapeThe90s.MetaProgression
{
    // Base class for upgrade effects. An effect pushes an upgrade's value to the player
    // through IPlayerPermanentUpgradeReceiver. The base version does nothing and is used for unknown types.
    public class UpgradeEffect
    {
        public virtual void Apply(float value, IPlayerPermanentUpgradeReceiver playerUpgrade){}
    }
}