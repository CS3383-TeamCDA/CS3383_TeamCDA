# UpgradeEffect

**Project:** Escape the 90s (Unity / C# PC build)
**Feature:** TL5 – Meta Progression & Persistent Upgrade System
**Classes:** `UpgradeEffect`, `HealthEffect`, `SpeedEffect`, `AttackEffect`, `MagnetRangeEffect` (`EscapeThe90s.MetaProgression`)
**Scope of this deliverable:** the classes that apply an upgrade's value to the player at the start of a run.

---

## 1. Description

`UpgradeEffect` is the base class for upgrade effects. Each subclass applies one upgrade's value to the player through `IPlayerPermanentUpgradeReceiver`, so the effects do not depend on any player class.

```csharp
public class UpgradeEffect
{
    public virtual void Apply(float value, IPlayerPermanentUpgradeReceiver playerUpgrade) { }
}
```

| Class | Behaviour |
| --- | --- |
| `UpgradeEffect` | Does nothing. Used for unknown upgrade types. |
| `HealthEffect` | If `value > 0`, calls `SetPermanentHealthBonus(value)`. |
| `SpeedEffect` | If `value > 0`, calls `SetPermanentSpeedBonus(value)`. |
| `AttackEffect` | If `value > 0`, calls `SetPermanentAttackBonus(value)`. |
| `MagnetRangeEffect` | Empty. The receiver has no magnet method yet. |

### How it is used

1. `UpgradeDefinition.Effect` creates the matching effect from its `type` on first access and caches it.
2. At the start of a run, `MetaProgressionManager.ApplyStartingBonuses()` calls `Effect.Apply(GetEffectValue(type), player)` for each definition.
3. The value is `baseValue + valuePerLevel * level`, so level 0 applies nothing unless `baseValue` is above 0.

Other code can also read a value directly with `IMetaProgressionManager.GetEffectValue`. This is how magnet code can use `MagnetRange` while `MagnetRangeEffect` is empty.

### Adding a new effect

1. Add a type at the end of `UpgradeType`.
2. Add a method to `IPlayerPermanentUpgradeReceiver` and its implementation.
3. Create a subclass of `UpgradeEffect` that calls it.
4. Add a case to the `Effect` switch in `UpgradeDefinition`.

---

## 2. Design Pattern: Strategy

The class diagram specifies **Strategy** for the effects. SourceMaking: define a family of algorithms, encapsulate each one, and make them interchangeable ([Strategy](https://sourcemaking.com/design_patterns/strategy)).

| Strategy role | In this code |
| --- | --- |
| Context | `UpgradeDefinition` (holds the `Effect`) |
| Strategy | `UpgradeEffect` (`Apply`) |
| Concrete strategies | `HealthEffect`, `SpeedEffect`, `AttackEffect`, `MagnetRangeEffect` |
| Client | `MetaProgressionManager.ApplyStartingBonuses` |

The manager calls `Apply` on every effect without checking which upgrade it is, so a new upgrade does not change the manager. See `UpgradeDefinitionDocumentation.md` for the full pattern notes and the differences from the diagram.

---

## 3. Notes and Limits

- `UpgradeEffect` is a concrete class with an empty virtual method, not abstract as in the diagram.
- Effects assume `playerUpgrade` is non-null. If the player is never found, `ApplyStartingBonuses` can throw a `NullReferenceException`.
- The receiver rounds health values to an int, so fractional values are rounded.
- **Not run in Unity:** the AI did not compile or run this code.

---

## 4. AI Interaction Log

Tool: Claude (Anthropic), chat interface. Inputs given to the AI: the project's C# files and the class diagram. Instructions: keep code succinct, avoid extra features, and write a documentation file for each class.

| # | Request | AI response | Outcome |
| --- | --- | --- | --- |
| 1 | How does the manager reach the player upgrade receiver? | Effects take `IPlayerPermanentUpgradeReceiver`, and the manager passes its `player` down. | `UpgradeEffect` subclasses. |
| 2 | Add comments to all `.cs` files without changing the code. | Added comments and an AI-use note to each effect file. | Comments only. |
| 3 | Add design patterns for `UpgradeEffect` from the class diagram. | Documented Strategy in `UpgradeDefinitionDocumentation.md`. | Documentation only. |
| 4 | Create a brief `UpgradeEffect` documentation file. | Wrote this file. | Documentation only. |

### Verification

The AI did not compile or run any code in Unity. All code should be checked in the Unity editor by the team.