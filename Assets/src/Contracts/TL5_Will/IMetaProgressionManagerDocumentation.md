# IMetaProgressionManager

**Project:** Escape the 90s (Unity / C# PC build)
**Feature:** TL5 – Meta Progression & Persistent Upgrade System
**Type:** `IMetaProgressionManager` (interface, `EscapeThe90s.Contracts`)
**Scope of this deliverable:** the contract other teams code against. It lists only what code outside the MetaProgression namespace needs.

---

## 1. Description

```csharp
using System;

namespace EscapeThe90s.Contracts
{
    public interface IMetaProgressionManager
    {
        // Read-only queries (no side effects)
        int Currency { get; }                          // needed by the shop UI to show the balance
        int GetUpgradeLevel(UpgradeType type);         // 0 if unknown
        float GetEffectValue(UpgradeType type);        // 0 if unknown

        event Action<int> OnCurrencyChanged;

        // Commands
        void AddCurrency(int amount);
        //public void ApplyStartingBonuses();
    }
}
```

`MetaProgressionManager` implements it (see `MetaProgressionManagerDocumentation.md`).

### Members

| Member | Behaviour | Intended callers |
| --- | --- | --- |
| `Currency` | Current balance. | Shop label (`CurrencyCounter`), HUD |
| `GetUpgradeLevel(type)` | Stored level, or 0 if unknown. | Shop bars |
| `GetEffectValue(type)` | Value of the upgrade at its current level, or 0 if no definition. | Gameplay code (health, speed, attack, magnet range) |
| `OnCurrencyChanged` | Raised with the new balance after a purchase or `AddCurrency`. | `CurrencyCounter`, the shop segment bars, any other display |
| `AddCurrency(amount)` | Adds currency if `amount > 0`, otherwise does nothing. | Enemy coin reward path |

### Left out on purpose

These are public on the manager but not in the contract, because only code inside `EscapeThe90s.MetaProgression` uses them: `CanPurchase`, `PurchaseUpgrade`, `ApplyStartingBonuses`, `RegisterPlayer`, `CreateSnapshot`, `RestoreSnapshot`. `ApplyStartingBonuses` is kept as a comment in the file as a reminder that it was considered and excluded.

---

## 2. Setup

1. The interface file needs `using System;` for `Action<int>`.
2. `UpgradeType` must be in `EscapeThe90s.Contracts` (same namespace as the interface) or imported with a `using`.
3. If the contracts folder has an assembly definition, it must not reference the MetaProgression assembly. The MetaProgression assembly references the contracts one, so `UpgradeType` stays on the contracts side.
4. Code that only needs read access can depend on `IMetaProgressionManager`. The shop bars use `MetaProgressionManager.Instance` directly because they call `CanPurchase` and `PurchaseUpgrade`.

---

## 3. Behaviour

| Situation | Result |
| --- | --- |
| `AddCurrency(0)` or a negative amount | No change, no event. |
| `AddCurrency(n)` with `n > 0` | Balance rises by `n`, `OnCurrencyChanged` fires. |
| `GetUpgradeLevel` for an unknown type | 0. |
| `GetEffectValue` for a type with no definition | 0. |

---

## 4. Notes and Limits

- **Anyone can call `AddCurrency`.** Being in the contract makes it public to every team. It ignores amounts of 0 or less, so it cannot drain the balance, but there is no cap and no check on the caller. By convention only the enemy coin reward path calls it. To enforce this, move it to a separate interface (for example `ICurrencyReceiver`) or make it `internal` in its own assembly definition. Without an `.asmdef`, `internal` covers the whole Unity project assembly, not a namespace.
- **No change event for levels.** `OnCurrencyChanged` covers the balance only, but it is also raised on every purchase, so the segment bars use it to refresh (and also refresh in `Start`).
- **Compile errors seen.** "`Action<>` could not be found" means a missing `using System;`. "`UpgradeType` could not be found" means a missing `using` or a namespace mismatch in the enum file.
- **Not run in Unity:** this code has not been compiled or tested in this environment.

---

## 5. AI Interaction Log

Tool: Claude (Anthropic), chat interface. Inputs given to the AI: the project's C# files. The class diagram image and Champion Document were referenced but were not visible in the conversation, so the design follows the existing code only. Instructions: keep code succinct, avoid extra features, and write a documentation file for each class.

| # | Request | AI response | Outcome |
| --- | --- | --- | --- |
| 1 | What should the public interface look like, given the team uses contracts? | Proposed read-only queries, commands and snapshot members, with preconditions and postconditions, and listed gaps in the code. | Contract draft. |
| 2 | The upgrade menu is in my namespace; what can be removed from the contract? | Listed which members the menu uses and proposed a minimal menu-facing interface. | Members reviewed by caller. |
| 3 | Functions such as `CanPurchase` are only used in my namespace; do they need to be in the contract? | No; only members used outside the namespace belong in it. Noted that `internal` is assembly-wide without an `.asmdef`. | Contract reduced to `Currency`, `GetUpgradeLevel`, `GetEffectValue`, `OnCurrencyChanged`, `AddCurrency`. |
| 4 | What is left to do so the system works with this contract? | Checklist: implement the interface in the manager, set `Instance`, fill `definitions`, implement the formulas, remove the editor `using`. | Manager implements the interface. |
| 5 | Errors: `UpgradeType` not found, then `Action<>` not found. | Add `using System;`, put `UpgradeType` in the contracts namespace or import it, check assembly definitions. | `using System;` added; `UpgradeType` in `EscapeThe90s.Contracts`. |
| 6 | Does this mean anyone can call `AddCurrency`? | Yes. Explained the limits and options (convention, separate interface, `internal` with `.asmdef`, cap). | Documented in Notes; no code change. |

### Verification

The AI did not compile or run any code in Unity. All code should be checked in the Unity editor by the team.