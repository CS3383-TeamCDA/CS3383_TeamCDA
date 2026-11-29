# UpgradeDefinition, UpgradeType and UpgradeEffect

Unity (C#) data layer for the meta progression system. `UpgradeType` identifies each upgrade, `UpgradeDefinition` holds the configuration for one upgrade, and the `UpgradeEffect` classes apply the upgrade's value to the player through `IPlayerPermanentUpgradeReceiver`.

It is read by `MetaProgressionManager` (see `MetaProgressionManagerDocumentation.md`). Other teams read the values through `IMetaProgressionManager.GetEffectValue` (see `IMetaProgressionManagerDocumentation.md`).

## UpgradeType

```csharp
namespace EscapeThe90s.Contracts
{
    public enum UpgradeType
    {
        Health,
        Speed,
        MagnetRange,
        Attack
    }
}
```

- Defined in its own file, `UpgradeType.cs`, in the `EscapeThe90s.Contracts` namespace, because the `IMetaProgressionManager` contract uses it.
- Every file that uses it needs `using EscapeThe90s.Contracts;` (the manager, `UpgradeDefinition`, `SaveSystem`, `UpgradeSegmentBar`). Without it the compiler reports "The type or namespace name 'UpgradeType' could not be found".
- The values have no explicit numbers, so they are 0 to 3 in the order above. Earlier, every value was assigned `= 0`, which made the Inspector unable to tell them apart.
- Values index `upgradeLevels` and are written to the save file. Do not reorder or renumber; add new types at the end.
- `Attack` is used by `UpgradeDefinition` and the segment bars (Damage).

## UpgradeDefinition

`UpgradeDefinition` is a `[System.Serializable]` plain class, not a `ScriptableObject`. Instances are configured in the manager's `definitions` list in the Inspector.

```csharp
[System.Serializable]
public class UpgradeDefinition
{
    [SerializeField] private UpgradeType type;
    [SerializeField] private float baseValue;
    [SerializeField] private float valuePerLevel;
    [SerializeField] private int baseCost;
    [SerializeField] private float costGrowth;
    [SerializeField] private int maxLevel;
    private UpgradeEffect effect;

    public UpgradeEffect Effect => effect ??= type switch
    {
        UpgradeType.Health => new HealthEffect(),
        UpgradeType.Speed => new SpeedEffect(),
        UpgradeType.MagnetRange => new MagnetRangeEffect(),
        UpgradeType.Attack => new AttackEffect(),
        _ => new UpgradeEffect()
    };

    public float GetEffectValue(int level) => baseValue + valuePerLevel * level;
    public int GetCost(int level) => Mathf.RoundToInt(baseCost + Mathf.Pow(costGrowth, level));
}
```

| Member | Purpose |
|---|---|
| `type` | Which `UpgradeType` this definition describes |
| `baseValue` / `valuePerLevel` | Effect value at level 0 and growth per level |
| `baseCost` / `costGrowth` | Cost of the first level and cost scaling |
| `maxLevel` | Highest purchasable level. Must equal the segment count of that upgrade's bar |
| `Effect` | The effect for this type, created on first access and cached (`??=`) |
| `GetEffectValue(level)` | `baseValue + valuePerLevel * level` |
| `GetCost(level)` | `baseCost + costGrowth^level`, rounded to an int |

Notes:

- The effect is created from `type` in code, so no effect needs assigning in the Inspector. `effect` has no `[SerializeField]` because `UpgradeEffect` is not serializable (Unity warned "type 'UpgradeEffect' is not [Serializable]; [SerializeField] is ignored"). It is rebuilt after each load.
- `[System.Serializable]` on the class is what lets the manager's list show its fields in the Inspector.
- Private fields with read-only `=>` properties keep the data read-only to gameplay code.
- `GetEffectValue` returns a bonus total, so `baseValue` should be 0 unless level 0 is meant to grant a bonus.

### Cost curve

`GetCost` **adds** `costGrowth^level` to `baseCost`; it does not multiply. Examples:

| Base Cost / Cost Growth | Level 0 to 4 cost |
|---|---|
| 1 / 1 (current test values) | 2, 2, 2, 2, 2 |
| 50 / 1.5 | 51, 52, 52, 53, 55 |

With realistic base costs the curve is almost flat. For a steeper curve, change the formula to `baseCost * Mathf.Pow(costGrowth, level)` (50 / 1.5 then gives 50, 75, 113, 169, 253). Earlier chat suggestions assumed the multiplied form; the file uses the additive form. With the multiplied form, `costGrowth` below 1 would make costs shrink as levels rise.

## UpgradeEffect

```csharp
public class UpgradeEffect
{
    public virtual void Apply(float value, IPlayerPermanentUpgradeReceiver playerUpgrade) { }
}
```

| Subclass | Behavior |
|---|---|
| `HealthEffect` | If `value > 0`, calls `SetPermanentHealthBonus(value)` |
| `SpeedEffect` | If `value > 0`, calls `SetPermanentSpeedBonus(value)` |
| `AttackEffect` | If `value > 0`, calls `SetPermanentAttackBonus(value)` |
| `MagnetRangeEffect` | Empty; the receiver has no magnet method yet |
| `UpgradeEffect` (base) | Does nothing; used for unknown types |

The manager calls `Apply(GetEffectValue(type), player)` for each definition at the start of a run. The effects depend only on the `IPlayerPermanentUpgradeReceiver` interface, not on player classes.

Two ways reach a player stat:

- **Push:** the effect classes apply the value to the receiver at the start of a run (health, speed, attack).
- **Pull:** because `GetEffectValue` is in the `IMetaProgressionManager` contract, other code can read any upgrade's value directly. This is how magnet code can use `MagnetRange` while `MagnetRangeEffect` is empty.

## Design Patterns

The class diagram (Hybrid: Facade, Strategy, Memento) specifies **Strategy** for this layer. Names and definitions follow [SourceMaking Design Patterns](https://sourcemaking.com/design_patterns).

### Strategy (behavioral)

SourceMaking: define a family of algorithms, encapsulate each one, and make them interchangeable, so the algorithm can vary independently of the clients that use it. Clients couple to the abstraction, not to a particular implementation.

| Strategy role | Diagram | In this code |
|---|---|---|
| Context | `UpgradeDefinition` «Strategy Context» | `UpgradeDefinition` (holds the `Effect`) |
| Strategy | `UpgradeEffect` «abstract» «Strategy» | `UpgradeEffect` with `virtual Apply(float value, IPlayerPermanentUpgradeReceiver playerUpgrade)` |
| Concrete strategies | `HealthEffect`, `SpeedEffect`, `MagnetRangeEffect` «ConcreteStrategy» | `HealthEffect`, `SpeedEffect`, `MagnetRangeEffect`, and `AttackEffect` |
| Client | `MetaProgressionManager` | `ApplyStartingBonuses`, which calls `Effect.Apply(...)` |

How it applies:

- The manager loops over `definitions` and calls `Apply` on each effect. It never checks which upgrade it is, so a new upgrade does not change the manager. This is the "Polymorphism" the diagram notes on `UpgradeEffect`.
- Each subclass holds one way to apply a value, through a different receiver method (`SetPermanentHealthBonus`, `SetPermanentSpeedBonus`, `SetPermanentAttackBonus`). `MagnetRangeEffect` is empty until the receiver has a magnet method.
- The effects depend only on `IPlayerPermanentUpgradeReceiver`, so they stay decoupled from the player classes ("program to an interface, not an implementation").
- SourceMaking calls Strategy a bind-once pattern. Here the strategy is chosen once, on first access to `Effect` (`??=`), and cached.
- SourceMaking notes that Strategy objects often make good Flyweights. These are stateless, and each definition holds one.

### Differences from the class diagram

| Diagram | Code |
|---|---|
| `UpgradeDefinition` is a «ScriptableObject» | A plain `[System.Serializable]` class, configured in the manager's `definitions` list |
| `UpgradeEffect.Apply(player, value)` is `{abstract}` | `Apply(value, playerUpgrade)` is `virtual` with an empty body, so the base class can be instantiated (it is used for unknown types) |
| `effect : UpgradeEffect` is assigned to each `UpgradeDefinition` in the editor | `effect` is not serialized (Unity cannot serialize `UpgradeEffect`); `Effect` creates the right subclass from `type` with a `switch` on first access |
| `UpgradeType` has Health, Speed, MagnetRange | Also has `Attack`, with an `AttackEffect` |
| `PlayerController` | `IPlayerPermanentUpgradeReceiver` |

## How It Is Used

1. Add one `UpgradeDefinition` entry per upgrade to the manager's `definitions` list and set its `type`, values, costs and `maxLevel`. The list appears in the Inspector once `MetaProgressionManager` is a `MonoBehaviour` on a GameObject and `definitions` has `[SerializeField]`.
2. No effect assignment is needed; `Effect` is chosen from `type`.
3. Keep each `type` unique. `GetDefinition` returns the first match, so a duplicate makes one entry unreachable.

To add a new upgrade:

1. Add a value at the end of `UpgradeType` in `EscapeThe90s.Contracts`.
2. Add a method to `IPlayerPermanentUpgradeReceiver` and its implementation (skip this if other code will read the value through `GetEffectValue` instead).
3. Create an `UpgradeEffect` subclass that calls it.
4. Add a case to the `Effect` switch in `UpgradeDefinition`.
5. Add a definition entry in the manager. `upgradeLevels` is sized from the enum, and `RestoreSnapshot` treats missing entries in older saves as 0. Check that `SaveSystem.Load` does not reject a save with fewer entries.

## Notes and Limits

- **Not run in Unity:** the AI did not compile or run this code.
- `MagnetRangeEffect` does nothing until a receiver method exists.
- `SpeedEffect` contains an unused `playerUpgrade` field that can be removed.
- Health values are rounded to an int by the receiver, so fractional `valuePerLevel` values are rounded.
- Inspector values reset if a serialized field is renamed or its type changes.

## Interaction Log

| # | Request | Response | Code generated |
|---|---|---|---|
| 1 | How and where should `UpgradeType` be defined? | Enum with explicit values, file placement, and steps for adding types. | `UpgradeType` |
| 2 | Should `type` in `UpgradeDefinition` be private or public? | Recommended `[SerializeField] private` fields with read-only properties. | `UpgradeDefinition` |
| 3 | How does the manager reach the player upgrade receiver? | Effects take `IPlayerPermanentUpgradeReceiver`; noted `Attack` was missing from the `Effect` switch. | `UpgradeEffect` subclasses, `AttackEffect` case |
| 4 | Unity warning: field `effect` is not `[Serializable]`, `[SerializeField]` ignored. | Removed the serialized `effect`, created it lazily from `type`, and added `[System.Serializable]` to the class. | `Effect` property, class attribute |
| 5 | How is `UpgradeDefinition` seen in the Inspector? | It only shows as a field of a `MonoBehaviour`; made the manager a component with a serialized `definitions` list and gave suggested values. | Manager setup |
| 6 | Purchases behaving unexpectedly with test values. | Debug logs showed the level loaded from an old save. Reviewing costs showed the additive `GetCost` formula, now documented above. | Documentation only |
| 7 | `UpgradeType` not found in the contract interface after it was added to the contracts namespace. | Explained that C# only finds a type in its own namespace or an imported one, so each file using it needs `using EscapeThe90s.Contracts;`; checked for duplicate files and assembly definitions. | `UpgradeType` in `EscapeThe90s.Contracts`, `using` added to the files that use it |
| 8 | Which parts of the effect system are needed given `GetEffectValue` is in the contract? | Noted gameplay code can read values directly, so the effect classes only matter for push-style bonuses. | Push and pull note |
| 9 | Add design patterns for `UpgradeEffect`, limited to the patterns in the class diagram. | Documented Strategy with the diagram's roles and listed differences between the diagram and the code. | Documentation only |

### Verification

The AI did not compile or run any code in Unity. All code should be checked in the Unity editor by the team.