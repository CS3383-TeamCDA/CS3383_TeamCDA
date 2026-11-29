// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
using System;

namespace EscapeThe90s.Contracts
{
    // Contract other teams code against. Lists only what code outside the MetaProgression namespace needs.
    // CanPurchase, PurchaseUpgrade, snapshots, etc. are deliberately left out (used only inside MetaProgression).
    public interface IMetaProgressionManager
    {
        // Read-only queries (no side effects)
        int Currency { get; }                          // needed by the shop UI to show the balance
        int GetUpgradeLevel(UpgradeType type);         // 0 if unknown
        float GetEffectValue(UpgradeType type);         // 0 if unknown

        // Raised with the new balance after a purchase or AddCurrency.
        event Action<int> OnCurrencyChanged;

        // Commands
        // Adds currency; amounts of 0 or less are ignored. Anyone can call it (no caller check).
        void AddCurrency(int amount);       
        //public void ApplyStartingBonuses();            

    }
}