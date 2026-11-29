// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
using TMPro;
using UnityEngine;

namespace EscapeThe90s.MetaProgression
{
    /// <summary>Shows the player's current currency in the upgrade menu.</summary>
    public class CurrencyCounter : MonoBehaviour
    {
        // Text element that displays the balance (assigned in the Inspector).
        [SerializeField] private TMP_Text label;

        // Subscribes to balance changes and shows the current balance.
        // If Instance is null here, no subscription is made and the label shows 0.
        private void OnEnable()
        {
            var manager = MetaProgressionManager.Instance;
            if (manager != null)
                manager.OnCurrencyChanged += Refresh;
            Refresh(manager != null ? manager.Currency : 0);
        }

        // Unsubscribes so a disabled counter is not called.
        private void OnDisable()
        {
            if (MetaProgressionManager.Instance != null)
                MetaProgressionManager.Instance.OnCurrencyChanged -= Refresh;
        }

        // Writes the balance to the label.
        private void Refresh(int currency)
        {
            label.text = currency.ToString();
        }
    }
}