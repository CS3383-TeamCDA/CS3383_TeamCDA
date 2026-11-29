// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
using System;
using UnityEngine;
using EscapeThe90s.Contracts;

namespace EscapeThe90s.MetaProgression
{
    // Configuration for one upgrade. A plain serializable class (not a ScriptableObject);
    // instances are set up in the manager's "definitions" list in the Inspector.
    [System.Serializable]
    public class UpgradeDefinition
    {
        [SerializeField] private UpgradeType type;       // which upgrade this describes (keep unique per list)
        [SerializeField] private float baseValue;        // effect value at level 0
        [SerializeField] private float valuePerLevel;    // value added per level
        [SerializeField] private int baseCost;           // base of the cost formula
        [SerializeField] private float costGrowth;       // exponent base in the cost formula
        [SerializeField] private int maxLevel;           // must equal the segment count of the shop bar
        // Not serialized (UpgradeEffect is not Serializable); created lazily from "type".
        private UpgradeEffect effect;

        // Read-only access to the private data.
        public UpgradeType Type => type;
        public float BaseValue => baseValue;
        public float ValuePerLevel => valuePerLevel;
        public int BaseCost => baseCost;
        public float CostGrowth => costGrowth;
        public int MaxLevel => maxLevel;
        // Picks the effect class for this type on first access, then caches it (??=).
        public UpgradeEffect Effect => effect ??= type switch
        {
            UpgradeType.Health => new HealthEffect(),
            UpgradeType.Speed => new SpeedEffect(),
            UpgradeType.MagnetRange => new MagnetRangeEffect(),
            UpgradeType.Attack => new AttackEffect(),
            _ => new UpgradeEffect()
        };

        // Bonus total at a level: baseValue + valuePerLevel * level.
        public float GetEffectValue(int level)
        {
            return baseValue + (valuePerLevel * level);
        } 
        // Cost of the next level. Note: costGrowth^level is ADDED to baseCost, not multiplied,
        // so with large base costs the curve is almost flat.
        public int GetCost(int level)
        {
            return Mathf.RoundToInt(baseCost + (Mathf.Pow(costGrowth, level)));
        }
    }
}