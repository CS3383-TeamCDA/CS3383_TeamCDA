# CurrencyCounterDocumentation

**Project:** Escape the 90s (Unity / C# PC build)
**Feature:** TL5 – Meta Progression & Persistent Upgrade System (shop UI)
**Class:** `CurrencyCounter` (`MonoBehaviour`)
**Scope of this deliverable:** a text label in the upgrade menu that shows the player's current currency.

---

## 1. Description

`CurrencyCounter` displays `MetaProgressionManager.Currency` in a text label. It reads the balance when the menu is enabled and updates whenever the manager raises `OnCurrencyChanged` (purchases and `AddCurrency`), so the number stays correct without polling in `Update`.

### Members

| Member | Purpose |
| --- | --- |
| `TMP_Text label` | The text element that shows the balance (set in the Inspector). |
| `void OnEnable()` | Subscribes to `OnCurrencyChanged` and shows the current balance. |
| `void OnDisable()` | Unsubscribes. |
| `void Refresh(int currency)` | Writes the value to the label. |

---

## 2. Setup

1. Under `UpgradeMenu`, create a **UI > Text - TextMeshPro** object (e.g. `CurrencyText`) where the counter should appear. Import TMP Essentials if prompted.
2. Add `CurrencyCounter` to it (or to `UpgradeMenu`).
3. Drag the TextMeshPro object into the `label` field.

If the project uses legacy UI text instead, replace `TMP_Text` with `UnityEngine.UI.Text` and remove `using TMPro;`.

---

## 3. Behaviour

| Situation | Result |
| --- | --- |
| Menu opens | Label shows the current balance. |
| Upgrade purchased | `OnCurrencyChanged` fires; label shows the reduced balance. |
| `AddCurrency` called (e.g. debug C key) | Label updates. |
| `MetaProgressionManager.Instance` is null | Label shows `0`; no subscription is made. |

---

## 4. Notes and Limits

- **`RemoveCurrency` does not update the label.** The testing-only `RemoveCurrency` changes currency without raising `OnCurrencyChanged`. To make the debug X key update the counter, add `OnCurrencyChanged?.Invoke(currency);` inside it.
- **Instance timing.** The counter subscribes in `OnEnable`, the same as `UpgradeSegmentBar`. `[DefaultExecutionOrder(-100)]` on the manager runs its `Awake` first, so `Instance` is normally set. If the manager is missing from the scene, or is created after the counter is enabled, the label shows `0` and misses updates.
- **No retry.** If `Instance` was null in `OnEnable`, the counter does not subscribe later. Disable and enable the object to recover.
- **Event must be raised.** The label only changes when `OnCurrencyChanged` is raised. `AddCurrency` and `PurchaseUpgrade` raise it; `RestoreSnapshot` does not.
- **Not run in Unity:** this code has not been compiled or tested in this environment.

### Troubleshooting

| Symptom | Cause and fix |
| --- | --- |
| Label never changes | Not subscribed (`Instance` null in `OnEnable`) or the event is not raised. Add the temporary logs below to tell which. |
| Label shows `0` on open although currency is higher | `Instance` was null in `OnEnable`. Check that the manager exists in the scene and is active. |
| Changes after C or a purchase, not after X | The testing-only `RemoveCurrency` does not raise the event. Add `OnCurrencyChanged?.Invoke(currency);` to it. |
| `NullReferenceException` in `Refresh` | The `label` field is empty. Drag the TextMeshPro object into it. |

Temporary diagnostics (remove afterwards):

```csharp
// in OnEnable, after the null check
Debug.Log($"Counter subscribed: {manager != null}");

// in Refresh
Debug.Log($"Counter refresh: {currency}");
```

- Log on open but none on change, and `subscribed: False`: the subscription was missed (timing).
- Log on open but none on change, and `subscribed: True`: the event is not raised by the action being tested.
- Logs appear but the text stays: `label` points at the wrong object.

---

## 5. AI Interaction Log

Tool: Claude (Anthropic), chat interface. Inputs given to the AI: the project's C# files. The system diagram image and Champion Document were referenced in the request but were not attached to this conversation, so the design follows the existing code only. Instructions: keep code succinct, avoid extra features, and write a documentation file for each class.

| # | Request | AI response | Outcome |
| --- | --- | --- | --- |
| 1 | Add a currency counter to the upgrade menu. | Wrote `CurrencyCounter`, which subscribes to `OnCurrencyChanged` and shows `Currency` in a TextMeshPro label. Flagged that `RemoveCurrency` does not raise the event. | First version of the class. |
| 2 | Explain `OnCurrencyChanged?.Invoke(currency);`. | Explained the event, the subscriber call, and `?.` as a null check for no subscribers. | Explanation only; no code change. |
| 3 | The count is not changing. | Listed causes: `RemoveCurrency` not raising the event, `Instance` null in `OnEnable`, empty `label`, debug keys not firing. Gave temporary logs. | Troubleshooting section added. |
| 4 | A log appears on open but none when currency changes. | Concluded the subscription was most likely missed because `Instance` was null in `OnEnable`, and suggested a `subscribed` log to confirm. The manager already has `[DefaultExecutionOrder(-100)]`, so a missing or late manager is the likelier cause. | Diagnostics documented; no code change kept. |

### Verification

The AI did not compile or run any code in Unity. All code and Inspector setup should be checked in the Unity editor by the team.