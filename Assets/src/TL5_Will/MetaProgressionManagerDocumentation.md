# MetaProgressionManager

Unity (C#) facade for the meta progression system. It owns the player's currency and upgrade levels, decides whether an upgrade can be bought, performs purchases, applies bonuses to the player at the start of a run, and creates or restores save snapshots. It listens for game state changes through the `IGameState` contract (see `GameStateListenerDocumentation.md`).

It works with `UpgradeDefinition` and the `UpgradeEffect` classes (see `UpgradeDefinitionDocumentation.md`) and applies bonuses through `IPlayerPermanentUpgradeReceiver` (see `PlayerPermanentUpgradeReceiverDocumentation.md`).

```csharp
[DefaultExecutionOrder(-100)]
public class MetaProgressionManager : DependencyBehaviour, IMetaProgressionManager, IDependent<IGameState>
```

## Fields and Properties

| Member | Type | Purpose |
|---|---|---|
| `Instance` | `static MetaProgressionManager` | Set in `Awake`, cleared in `OnDestroy`; used by the UI scripts |
| `currency` | `int` | Current meta currency (serialized) |
| `cache` | `static SaveData` | Carries state between scenes; null until first use |
| `upgradeLevels` | `int[]` | Level of each upgrade, indexed by `(int)UpgradeType` |
| `definitions` | `List<UpgradeDefinition>` | One definition per upgrade |
| `gameState` | `IGameState` | Injected game state contract |
| `player` | `IPlayerPermanentUpgradeReceiver` | Receiver the bonuses are applied to |
| `Currency` | `int` (property) | Read-only access to `currency` |
| `OnCurrencyChanged` | `event Action<int>` | Raised when currency changes |

## Methods

| Method | Behavior |
|---|---|
| `Inject(IGameState)` | Called by the service container. Unsubscribes from any previous `gameState`, stores the new one, subscribes `HandleStateChanged` to `OnStateTypeChanged` |
| `Awake()` | `protected override`. Calls `base.Awake()`, sets `Instance`, restores from `cache` or `SaveSystem.Load()`, then refreshes `cache` |
| `OnDestroy()` | Unsubscribes from `gameState` and clears `Instance` if it is this object |
| `HandleStateChanged(change)` | When `CurrentStateType` is `Playing`, starts `ApplyWhenPlayerExists` |
| `ApplyWhenPlayerExists()` | Coroutine. Looks for an `IPlayerPermanentUpgradeReceiver` for up to 120 frames (about 2 s), then calls `ApplyStartingBonuses` |
| `RegisterPlayer(receiver)` | Called by the player on spawn; applies bonuses at once if a run is already `Playing` |
| `AddCurrency(amount)` | Adds currency if `amount > 0`, refreshes `cache`, raises `OnCurrencyChanged` |
| `GetUpgradeLevel(type)` | Returns the stored level, or 0 if none exists |
| `GetEffectValue(type)` | Returns the definition's `GetEffectValue(level)` at the current level, or 0 if no definition |
| `CanPurchase(type)` | No side effects. False if the definition is missing, the upgrade is at max level, or currency is insufficient |
| `PurchaseUpgrade(type)` | Calls `CanPurchase`, deducts the cost, increments the level, refreshes `cache`, raises `OnCurrencyChanged`, saves to disk, returns `true` on success |
| `ApplyStartingBonuses()` | For each definition with an effect, calls `Effect.Apply(GetEffectValue(type), player)` |
| `CreateSnapshot()` | Returns a new `SaveData` with currency and a cloned levels array |
| `RestoreSnapshot(data)` | Restores currency and levels; levels clamped to `0..MaxLevel`, missing entries default to 0, null data is ignored |
| `GetDefinition(type)` | Private helper that finds the definition matching a type |

## Persistence Across Scenes

Each scene contains its own `MetaProgressionManager`. State moves between scenes through the static `cache`, which is refreshed in `Awake`, `AddCurrency` and `PurchaseUpgrade`. `Awake` restores from `cache`, or from `SaveSystem.Load()` on the first load, then sets `Instance` to the current scene's manager.

```csharp
protected override void Awake()
{
    base.Awake();
    Instance = this;
    RestoreSnapshot(cache ?? SaveSystem.Load());
    cache = CreateSnapshot();
}
```

Notes:

- `DontDestroyOnLoad` with a destroy-the-duplicate guard was tried first. It broke currency rewards, because enemies and UnityEvents wired in the Inspector pointed at the scene's manager, which the guard destroyed. The per-scene manager keeps those references valid.
- The cache is refreshed on every change instead of in `OnDestroy`, because the old scene's `OnDestroy` and the new scene's `Awake` can run in either order.
- `DependencyBehaviour` has its own `Awake`. Declaring `Awake` without `override` hides it, which produced the compiler warning, so `override` was used and `base.Awake()` is called so the dependency setup still runs. This requires `DependencyBehaviour.Awake` to be `protected virtual`.
- After the first load the cache wins over the Inspector `currency` value.
- Disk saves happen only on purchase. Currency earned but not spent is lost if the game closes before a purchase.
- If Domain Reload is disabled in the editor, `cache` survives between play sessions and can show stale data.
- Every scene needs a manager with `definitions` assigned (use a prefab).

## Game State Listener

```csharp
public void Inject(IGameState dependency)
{
    if (gameState != null) gameState.OnStateTypeChanged -= HandleStateChanged; // in case of re-injection
    gameState = dependency;
    if (gameState != null) gameState.OnStateTypeChanged += HandleStateChanged;
}
```

- `IDependent<IGameState>` is how the service container finds this class and calls `Inject`.
- Unsubscribing first stops a duplicate subscription if the container injects twice.
- `[DefaultExecutionOrder(-100)]` only orders `Awake` relative to other scripts. It does not guarantee the game state has entered its first state.

## Applying Bonuses to the Player

`MetaProgressionManager` does not create `PlayerPermanentUpgradeReceiver`. It is a component on the player, which Unity creates when the player loads. The manager only holds it through the `IPlayerPermanentUpgradeReceiver` interface. Bonuses are applied in two places so the order of events does not matter:

1. `HandleStateChanged` runs `ApplyWhenPlayerExists` when the state becomes `Playing`; the coroutine waits up to about 2 s for a receiver to exist.
2. A receiver that calls `RegisterPlayer` on spawn gets bonuses applied at once if the state is already `Playing`.

## How It Is Used

1. On startup, `Awake` restores from the static `cache`, or from `SaveSystem.Load()` the first time.
2. The service container calls `Inject(IGameState)`.
3. The UI calls `CanPurchase(type)` to enable or disable a button, and `PurchaseUpgrade(type)` when pressed. The returned `bool` indicates success.
4. Enemies and other systems call `AddCurrency(amount)` through their scene's manager or `Instance`.
5. When the game state becomes `Playing`, bonuses are applied to the player.

Setup: add one `UpgradeDefinition` per `UpgradeType` to `definitions`. Only one manager should exist per scene.

## Notes and Limits

- **Every currency change must raise the event.** `CurrencyCounter` and the shop bars update only from `OnCurrencyChanged`. If a testing-only `RemoveCurrency` is added, it must call `OnCurrencyChanged?.Invoke(currency);` or the label will not follow it.
- **Not run in Unity:** the AI did not compile or run this code.
- `ApplyStartingBonuses` does not check that `player` is non-null. `ApplyWhenPlayerExists` calls it even after giving up, so a missing player raises a `NullReferenceException` in the effects.
- `PlayerPermanentUpgradeReceiver` as shared does not call `RegisterPlayer`, so the manager relies on the `FindObjectsByType` search.
- `ApplyWhenPlayerExists` uses `FindObjectsByType<MonoBehaviour>()` each frame while waiting, which is slow if it runs often.
- `HandleStateChanged` uses `CurrentStateType` rather than the data in `GameStateChange`, because that type's members were not shared with the AI.
- `using UnityEditor.Overlays;` in the file will break a player build and should be removed.

## Design Patterns

The class diagram "Meta Progression & Persistent Upgrade System (Hybrid: Facade, Strategy, Memento)" specifies three patterns. Names and definitions follow [SourceMaking Design Patterns](https://sourcemaking.com/design_patterns). The manager plays a part in all three. The diagram also records that Factory and Singleton were dropped from the original 5-pattern design, so they are not documented here.

### Facade (structural), «Facade» in the diagram

SourceMaking: a Facade provides a unified, higher-level interface to a subsystem so it is easier to use, and the client is coupled to the Facade only.

| Facade role | In this code |
|---|---|
| Facade | `MetaProgressionManager` |
| Subsystem | Currency and levels, `UpgradeDefinition` cost and value formulas, the `UpgradeEffect` classes, `SaveSystem`, and the player receiver |
| Clients | Shop UI (`UpgradeSegmentBar`, `CurrencyCounter`), enemy coin rewards, gameplay code reading upgrade values |

How it applies:

- The diagram lists the Facade's operations: `AddCurrency`, `GetUpgradeLevel`, `GetEffectValue`, `CanPurchase`, `PurchaseUpgrade`, `ApplyStartingBonuses`, `CreateSnapshot` and `RestoreSnapshot`. Clients use these and never touch `UpgradeDefinition`, the effects or `SaveSystem` directly.
- `PurchaseUpgrade(type)` is one call for the client. Behind it the manager checks the definition, computes the cost, deducts currency, raises the level, refreshes the cache, raises `OnCurrencyChanged` and saves to disk.
- `ApplyStartingBonuses()` hides which effect belongs to which upgrade.
- `IMetaProgressionManager` is the narrow face for other teams (`Currency`, `GetUpgradeLevel`, `GetEffectValue`, `OnCurrencyChanged`, `AddCurrency`). The shop bars use the concrete class because they also need `CanPurchase` and `PurchaseUpgrade`.

Limit: SourceMaking warns that a Facade should stay a simple facilitator and not become an all-knowing "god" object. This manager also listens for game state and searches for the player, so keep new features out of it where possible.

### Memento (behavioral), «Originator» in the diagram

SourceMaking: capture and externalize an object's internal state, without violating encapsulation, so it can be restored later. Roles: Originator, Memento, Caretaker.

| Memento role | In this code |
|---|---|
| Originator | `MetaProgressionManager` (`CreateSnapshot`, `RestoreSnapshot`) |
| Memento | `SaveData` (`currency`, `upgradeLevels`) |
| Caretaker | `SaveSystem` (see `SaveSystemDocumentation.md`) |

How it applies:

- `CreateSnapshot()` copies the state into a new `SaveData`. The levels array is cloned, so later changes do not alter the snapshot.
- `RestoreSnapshot(data)` reinstates the state and validates it: levels clamped to `0..MaxLevel`, negative currency clamped to 0, null ignored.
- `Awake` restores from the static `cache` (a snapshot kept between scenes) or from `SaveSystem.Load()` on the first load. `PurchaseUpgrade` is the "check point" that writes the snapshot to disk.

Difference from the textbook version: `SaveData` has public fields, so it is not opaque to other code. `JsonUtility` needs serializable fields.

### Strategy (behavioral), manager as the client

SourceMaking: define a family of algorithms, encapsulate each one, and make them interchangeable. The manager does not implement any strategy; it is the client that uses them.

- `ApplyStartingBonuses()` loops over `definitions` and calls `Effect.Apply(GetEffectValue(type), player)` on each, without checking which upgrade it is.
- The strategy classes and the Context are described in `UpgradeDefinitionDocumentation.md`.

### Differences from the class diagram

| Diagram | Code |
|---|---|
| `ApplyStartingBonuses(player : PlayerController)` | `ApplyStartingBonuses()` uses the stored `player` field, typed `IPlayerPermanentUpgradeReceiver`, set by `RegisterPlayer` or the `FindObjectsByType` search |
| `PlayerController` | The manager and effects depend on `IPlayerPermanentUpgradeReceiver`, not on a player class |

## Interaction Log

| # | Request | Response | Code generated |
|---|---|---|---|
| 1 | What should `CanPurchase` and `PurchaseUpgrade` look like using `type`? | Provided both methods plus a `GetDefinition` helper. | `GetDefinition`, `CanPurchase`, `PurchaseUpgrade` |
| 2 | Should `type` in `UpgradeDefinition` be private or public? | Recommended private serialized fields with read-only properties. | Manager uses `def.Type`, `def.MaxLevel` |
| 3 | Best way to return `SaveData` from `CreateSnapshot`? | Confirmed returning a new `SaveData` with a cloned array. | `CreateSnapshot`, `RestoreSnapshot` |
| 4 | How to listen to a game state change from `IGameState`. | Explained subscribing to `OnStateTypeChanged` and unsubscribing on destroy. | Listener pattern |
| 5 | How to obtain the game state from a service container. | Settled on the container's `Inject(IGameState)`. | `Inject` |
| 6 | Execution order -100 may run before the game state exists. | Recommended reacting to the event and catching up later. | `HandleStateChanged`, `ApplyWhenPlayerExists` |
| 7 | Compiler warning that `Awake` hides `DependencyBehaviour.Awake`. | Recommended `override` with `base.Awake()`. | `Awake` override |
| 8 | `Inject` ran with a non-null dependency but the field looked null. | Explained the field is null before assignment. | Debug check only (not kept) |
| 9 | How to make the manager persist through scene changes. | Suggested `DontDestroyOnLoad` with a singleton guard. | Later replaced (see 10) |
| 10 | Persistence broke enemy currency rewards; can old wiring keep working? | Replaced it with a per-scene manager and a static `cache` refreshed on every change. | `cache`, `Awake`, `AddCurrency`, `PurchaseUpgrade` updates |
| 11 | How does the manager instantiate the player upgrade receiver? | Explained it does not; it is a player component. Effects take the receiver, and the manager passes `player` down. | `ApplyStartingBonuses` using `player`, `RegisterPlayer` |
| 12 | Add a currency counter to the upgrade menu; it does not update. | Wrote `CurrencyCounter` (see `CurrencyCounterDocumentation.md`) and traced the missing update to the subscription or to a currency change that does not raise `OnCurrencyChanged`. | Note added that every currency change, including any `RemoveCurrency`, must raise the event. |
| 13 | Add design patterns for the manager, limited to the patterns in the class diagram. | Documented Facade, Memento and Strategy (as client), plus differences from the diagram. | Documentation only |

### Verification

The AI did not compile or run any code in Unity. All code should be checked in the Unity editor by the team.