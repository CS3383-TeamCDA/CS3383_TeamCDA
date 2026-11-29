// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
namespace EscapeThe90s.Contracts
{
    // Identifies each permanent upgrade. Lives in Contracts because IMetaProgressionManager uses it.
    // Values are used as indexes into upgradeLevels and are written to the save file:
    // never reorder or renumber; add new types at the end.
    public enum UpgradeType
    {
        Health,
        Speed,
        MagnetRange,
        Attack
    }
}