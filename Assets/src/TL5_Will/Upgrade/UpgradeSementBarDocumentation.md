# UpgradeSegmentBarDocumentation

**Project:** Escape the 90s (Unity / C# PC build)
**Feature:** TL5 – Meta Progression & Persistent Upgrade System (shop UI)
**Class:** `UpgradeSegmentBar` (`MonoBehaviour`)
**Scope of this deliverable:** a segmented level bar for one upgrade, where the + button buys the next level immediately.

---

## 1. Description

Shows an upgrade's level as a row of segments. Each segment is an `Image`; the first *level* segments are enabled and the rest are hidden. Pressing + calls `MetaProgressionManager.PurchaseUpgrade(type)` and then clears the button's selection. The bar refreshes whenever the manager raises `OnCurrencyChanged`, so a segment appears only if the purchase succeeded (enough currency, below max level). The + button follows `CanPurchase(type)`: it is disabled when the upgrade is at max level or the player cannot afford the next level.

### Members

| Member | Purpose |
| --- | --- |
| `UpgradeType type` | Which upgrade this bar displays (set in the Inspector). Must be unique per bar. |
| `Button plusButton` | The + button for this upgrade. Each bar needs its own button. |
| `Image[] segments` | The segment images, left to right. Their count should equal the upgrade's `MaxLevel`. |
| `void Refresh()` | Reads `GetUpgradeLevel(type)`, enables that many segments, and sets `plusButton.interactable` from `CanPurchase(type)`. |
| `void HandleCurrencyChanged(int)` | Calls `Refresh()` when `OnCurrencyChanged` fires. |

The component subscribes to the button and to `MetaProgressionManager.OnCurrencyChanged` in `OnEnable`, unsubscribes from both in `OnDisable`, and calls `Refresh()` in `OnEnable` and in `Start`. `Start` also subscribes to `OnCurrencyChanged` (after unsubscribing, so it never subscribes twice). This covers the case where the bar enabled before the manager's `Awake` set `Instance`:

```csharp
private void Start()
{
    var m = MetaProgressionManager.Instance;
    if (m != null)
    {
        m.OnCurrencyChanged -= HandleCurrencyChanged;
        m.OnCurrencyChanged += HandleCurrencyChanged;
    }
    Refresh();
}
``` The event replaces the old refresh after each click, so a purchase made through any bar, or coins awarded while the shop is open, updates every bar and button.

After the purchase attempt, the click handler calls `EventSystem.current?.SetSelectedGameObject(null)` (needs `using UnityEngine.EventSystems;`). A clicked button stays *Selected*, and Unity ranks Selected above Highlighted, so without this the hover sprite would not show again until another button was clicked.

The `Start` call matters on relaunch: `Start` runs after every `Awake`, so the manager has already loaded the save and the bar shows the saved level.

### Relation to the contract

- `UpgradeType` is in `EscapeThe90s.Contracts`, so the file needs `using EscapeThe90s.Contracts;`.
- The bar uses four manager members: `GetUpgradeLevel` and `OnCurrencyChanged` (both in the `IMetaProgressionManager` contract), and `CanPurchase` and `PurchaseUpgrade` (not in the contract, because only this namespace calls them).
- Because `CanPurchase` and `PurchaseUpgrade` are not in the interface, the bar reads the concrete `MetaProgressionManager.Instance`, not `IMetaProgressionManager`.

---

## 2. Setup

1. Cut the supplied bar art into two sprites: the frame and a single segment.
2. Under `UpgradeMenu`, create a `HealthBar` object between the - and + buttons with an `Image` using the frame sprite.
3. Add a child `Segments` object with a **Horizontal Layout Group** (Control Child Size and Child Force Expand on width and height, small spacing, padding to sit inside the frame).
4. Add one child `Image` per level using the segment sprite (duplicate with Ctrl+D).
5. Add `UpgradeSegmentBar` to `HealthBar`. Set `type`, drag in the + button, and drag the segment images into `segments` (lock the Inspector to select all at once).
6. Repeat for Speed, Damage (Attack) and Mag Range. When a bar is duplicated, reassign its `plusButton` and `type`; a copy still points at the original's button.
7. The scene needs an `EventSystem` (with an input module that matches the project's input system), the Canvas needs a `GraphicRaycaster`, and the button's **On Click ()** list should be empty (the script adds its own listener). The click handler uses `EventSystem.current`, so the script needs `using UnityEngine.EventSystems;`.

### Button sprites (idle and hover)

The idle and hover images use the Button's built-in **Sprite Swap**; no script change is needed.

1. Import both images with **Texture Type** set to *Sprite (2D and UI)* and click Apply. For pixel art also set **Filter Mode** to *Point (no filter)* and **Compression** to *None*.
2. On the button's `Image`, set **Source Image** to the idle sprite (**Set Native Size** if the button should match the art).
3. On the `Button`, set **Transition** to *Sprite Swap* and check that **Target Graphic** is the button's own `Image`.
4. Set **Highlighted Sprite** to the hover image.
5. Set **Selected Sprite** to the idle image. The click handler clears the selection, so this is only a fallback in case a button is selected another way (for example with the keyboard).
6. **Pressed Sprite** is optional (leave empty or reuse the hover image). **Disabled Sprite** is shown when `Refresh` makes the button not interactable (upgrade unaffordable or at max level). Set it to a greyed-out sprite, or with Color Tint set **Disabled Color**.
7. Repeat for every + and - button. Copy Component and Paste Component Values saves time when the art is shared.

---

## 3. Behaviour

| Situation | Result |
| --- | --- |
| Shop opens or scene starts | Bar shows the saved level. |
| + pressed, purchase succeeds | Currency is deducted, level rises by one, progress is saved, `OnCurrencyChanged` fires and every bar refreshes (one more segment appears here). The button's selection is cleared. |
| Not enough currency for the next level | + is disabled (Disabled sprite or colour, no hover). |
| Upgrade at max level | + is disabled. |
| Currency changes elsewhere (another upgrade bought, `AddCurrency` called) | Every bar refreshes; each + button enables or disables to match `CanPurchase`. |
| Mouse over an enabled button | Hover sprite shows, including right after a click; idle sprite returns when the mouse leaves. |
| `MetaProgressionManager.Instance` is null | Bar shows empty; + is disabled; no event is received. |
| More levels than segments | Extra levels are not shown. |

---

## 4. Notes and Limits
- **`Instance` is set in `MetaProgressionManager.Awake`.** The bar reads it in `Start` and `OnEnable` and subscribes to `OnCurrencyChanged` in `OnEnable`, so the manager must exist in the scene; if it does not, the bar stays empty and + is disabled. If `Instance` is still null in `OnEnable` (the bar enabled before the manager's `Awake`), the `Start` subscription recovers it, because every `Awake` has run by then. Script Execution Order is an alternative, but the manager already has `[DefaultExecutionOrder(-100)]`, so this race is only possible if the manager is created later than the bar.
- **Segment count** must be set by hand to match each upgrade's `MaxLevel`.
- **A full bar disables its + button.** `CanPurchase` is false at max level, so + shows its Disabled state. A save with high levels (for example 20 of 20) starts with + disabled; delete the save file to reset (see Troubleshooting).
- **Selection is cleared on click.** Hover works after every click, but keyboard or gamepad focus is lost after each purchase. This suits a mouse-driven menu.
- **Refresh is event-driven.** `Refresh` runs on enable, in `Start`, and on `OnCurrencyChanged`. `RestoreSnapshot` does not raise the event, so a restore while the shop is open does not update the bars until `Refresh` runs.
- **The event fires on every purchase,** even if the balance does not change (for example a cost of 0), so segments still update.
- **Not run in Unity:** this code has not been compiled or tested in this environment.

### Troubleshooting

| Symptom | Cause and fix |
| --- | --- |
| Several levels bought per press | Bars share one `plusButton`, a leftover On Click entry exists, or two bar components sit on one object. Give each bar its own button, clear On Click, keep one component per object. |
| Bar full or too high after relaunch | The save file holds levels from earlier test runs. Delete `metaprogression.json`. |
| Bar empty after relaunch | Check the Console for a null `Instance`, `segments` cleared by a recompile (re-drag them), or a load error. |
| Changing one bar changes all | Inspector multi-selection or a locked Inspector, not the script. |
| `UpgradeType` could not be found | Add `using EscapeThe90s.Contracts;` to the file. |
| No hover effect | The scene has no `EventSystem` (GameObject > UI > Event System). |
| Hover never triggers | Another `Image` (frame or background) sits on top of the button with **Raycast Target** on. Turn it off on non-interactive images. |
| Hover image stays after a click | The click handler should clear the selection. Check that the scene has an `EventSystem` and that `using UnityEngine.EventSystems;` compiles. As a fallback, set **Selected Sprite** to the idle sprite. |
| Tint shows over the sprite | **Transition** is still *Color Tint*. Switch it to *Sprite Swap*. |
| + is always disabled | `Instance` is null, the upgrade has no entry in `definitions`, `maxLevel` is 0, the bar is full, or the balance is below the next cost. These are the inputs of `CanPurchase`. |
| One bar (for example Mag Range) stays disabled while the others enable after pressing C | The bar missed its `OnCurrencyChanged` subscription because `Instance` was null in `OnEnable`. Subscribe in `Start` as well (see Description). Confirm with the `CanPurchase` log in `MetaProgressionManagerDocumentation.md`: if the log line for that type appears after pressing C but the button stays disabled, the bar is not refreshing. |
| All + buttons disabled at the start of a test | Currency is 0, so `currency >= GetCost(level)` is false for every upgrade. This is correct behaviour. Press the debug key (C) to add currency. |
| Other bars do not update after a purchase | The bar did not subscribe because `Instance` was null in `OnEnable`. Check the manager exists in the scene. |

Save file location (`<CompanyName>` and `<ProductName>` are set in Project Settings → Player):

- **Windows:** `%USERPROFILE%\AppData\LocalLow\<CompanyName>\<ProductName>\metaprogression.json`
- **macOS:** `~/Library/Application Support/<CompanyName>/<ProductName>/metaprogression.json`
- **Any platform:** log `Application.persistentDataPath` to get the folder.

---

## 5. AI Interaction Log

Tool: Claude (Anthropic), chat interface. Inputs given to the AI: the project's C# files, the class diagram image, and the Champion Document. Instructions: keep code succinct, avoid extra features, and write a documentation file for each class.

| # | Request | AI response | Outcome |
| --- | --- | --- | --- |
| 1 | How to add a bar between the upgrade buttons, built from segments like the reference image, where + adds a chunk and - removes one. | Proposed a frame `Image` with one `Image` per level, and wrote `UpgradeSegmentBar`: + calls `PurchaseUpgrade`, `Refresh` shows `level` segments. Noted that the design has no refund, so the - button cannot be wired. | First version of the class. |
| 2 | Step-by-step creation of the bar in Unity with a white background and black segments, and where the stretch anchor preset is. | Gave the setup steps using plain coloured `Image`s (no sprites) and the Alt+Shift stretch preset in the Rect Transform header. | Bars built in the scene. |
| 3 | Troubleshooting: the bar's Type kept reverting to Speed, then changing one bar changed all of them. | Found that every `UpgradeType` value was assigned `= 0`, so Unity could not tell them apart; fix is to remove the assignments. For the second problem: multi-selection or a locked Inspector, not the script. | Enum corrected; bars set individually. |
| 4 | What is needed to make the bars work. | Listed the manager setup: `Instance`, populated `definitions`, `maxLevel` matching segments, test currency. | Manager configured in the scene. |
| 5 | First purchase works, later ones fail; then several levels bought per press. | Suggested debug logs in `OnPlusClicked` and `PurchaseUpgrade`. The log showed one click, one purchase, and level 20 of 20 loaded from an old save. Cause was an inflated save, not the click handler. | Save file deleted; logs removed. |
| 6 | How to show the saved levels when relaunching. | Explained the `OnEnable` vs `Awake` timing and added a `Refresh()` call in `Start`. An event-based version (`OnChanged`) was tried first and replaced by the simpler version after the bars stopped updating. | `Start` refresh added; click handler calls `Refresh()` again. |
| 7 | Where is the save file on macOS? | Gave the `Application Support` path and the `persistentDataPath` log. | Path recorded in Troubleshooting. |
| 8 | I have idle and hover images for the upgrade buttons; how do I implement them? | Explained Sprite Swap on the Button: idle as Source Image, hover as Highlighted Sprite, idle as Selected Sprite, plus EventSystem and Raycast Target checks. | Scene setup only; no code change. Added to Setup and Troubleshooting. |
| 9 | `UpgradeType` not found after moving it to the contracts namespace. | Each file using the enum needs `using EscapeThe90s.Contracts;`. | `using` added to the bar; noted in Troubleshooting. |
| 10 | The hover state did not return after pressing + until a different button was pressed; the goal was a glow on hover only. | Explained that Selected outranks Highlighted. Added `EventSystem.current?.SetSelectedGameObject(null)` to the click handler, with `using UnityEngine.EventSystems;`. | Hover glow works after every click. |
| 11 | Put the + button in its deactivated state when the player cannot afford the upgrade or it is at max level. | Added `plusButton.interactable = manager != null && manager.CanPurchase(type)` to `Refresh`. | + shows its Disabled state when a purchase is not possible. |
| 12 | Other bars' buttons did not update when buying one upgrade used up the currency. | Subscribed each bar to the manager's `OnCurrencyChanged` in `OnEnable` and `OnDisable`, with `HandleCurrencyChanged` calling `Refresh`, and removed the manual refresh from the click handler. An `OnChanged` event was proposed first and replaced by the contract's `OnCurrencyChanged`. | All bars and buttons stay in sync with the balance. |
| 13 | The Mag Range + button is stuck on disabled. | Listed the `CanPurchase` conditions and added a temporary diagnostic log. The log showed a definition for every type with `max=20`, `cost=2` and `currency=0`, so the buttons were disabled only because the balance was 0 (no definition, `maxLevel` or enum index fault). The remaining suspect was a missed subscription if the bar enables before `Instance` is set, so a subscribe-in-`Start` fallback was added. Not confirmed: the log did not show whether Mag Range enabled after pressing C. | `Start` subscribes to `OnCurrencyChanged` (unsubscribe first); Troubleshooting rows added. |

### Verification

The AI did not compile or run any code in Unity. All code and Inspector setup were to be checked in the Unity editor by the team.