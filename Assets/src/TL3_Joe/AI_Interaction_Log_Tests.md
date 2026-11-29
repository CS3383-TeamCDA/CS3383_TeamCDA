# AI Interaction Log: TL3 Tests

Nov 29, 2026 · Joe

I used Claude Code (Anthropic) in VS Code on Nov 3 and Nov 22, 2026 for the TL3 Power-Up & Ability System tests. On Nov 3, a test I already had caught a bug that the AI had brought into `SpeedBoostEffect.Apply()`, and the AI fixed it and documented it in the test. On Nov 22, the AI wrote three new test files and a test helper covering Magnet, Shield, `PowerUpManager`, and the `PlayerPowerUpTarget` adapter. I ran every test in Unity's Test Runner and sent the failures back to the AI to fix.

## Tool and scope

| Item | Detail |
| --- | --- |
| Tool | Claude Code (Anthropic), in the VS Code extension, with access to the project files |
| Feature | TL3 Power-Up & Ability System, CS3383 Team CDA, "Escape the 90s" |
| Inputs I gave it | The project repo (my TL3 code, my existing tests, and TL6's `PlayerHealth` and controller contract) plus Test Runner failure output I pasted in |
| What the AI did | Fixed a bug one of my tests caught, wrote new test files and a fake controller, updated the test assembly references, and diagnosed failing tests |
| What stayed mine | Running the tests in Unity, reporting failures, deciding what to commit, and the code being tested |

This log covers only the test work done with Claude Code. Writing `SpeedBoostEffect.Apply()` and the scaffolding are logged separately. `BindingTestsTL3.cs`, `SpeedBoostEffectTests.cs`, `MockPowerUpTarget.cs`, and `Stress_Test_Spawner.cs` existed before these sessions and are not covered here.

## Interaction log

Oldest first. Prompts are quoted from my messages.

| # | Date | My prompt | AI output | What I did with it |
| --- | --- | --- | --- | --- |
| 1 | Nov 3 | "is this a better option then the way it was done before?" (about my `SpeedBoostEffect.Apply()`), then "yes" to its suggested cleanup | Said the version was partly better, then rewrote `Apply()`. The rewrite dropped the 2.5x clamp as redundant, since `MaxStacks` already limits the stack count | Ran my existing `SpeedBoostEffectTests` in Unity |
| 2 | Nov 3 | "This test failed:" with the output of `Apply_MisconfiguredMaxStacks_StillCapsAt2_5` (expected 2.5, was 6.0) | Explained that with `MaxStacks` set to 10, nothing capped the result. Added `MaxMultiplier = 2.5f` as a class constant and changed `Apply()` to `Mathf.Min(1f + BonusPerStack * stacks, MaxMultiplier)` | Kept the fix and re-ran the tests |
| 3 | Nov 3 | "Add a comment to the test file that says what the error was that the code caught" | Added a `<summary>` above the test describing the bug, the 6.0 result, and the separate hard cap that fixed it | Kept the comment |
| 4 | Nov 3 | "is it normal to have multiple assembly def across the project" | Yes: one assembly per person, a separate test assembly each (`Tests_TL3` references `Joe.Game`), no circular references allowed | No change; used it to understand why `Tests_TL3` can see my classes |
| 5 | Nov 22 | "what is needed to finish my TL3 work?" | Listed remaining items, including "12 tests, covering Speed Boost and bindings. There are none for Magnet, Shield, `PowerUpManager` stacking and expiry, or the contract event" | Decided to add tests next |
| 6 | Nov 22 | "lets add some tests" | Read my existing tests and mock to match their style, then wrote `EffectTestsTL3.cs`, `PowerUpManagerTests.cs`, `PlayerPowerUpTargetTests.cs`, and `FakePlayerController.cs`. Added the TL6 assembly to `Tests_TL3.asmdef`. Said it could not run or compile them because Unity had the project open | Ran them in the PlayMode Test Runner |
| 7 | Nov 22 | "SpeedBoost_ThroughManager_ReachesControllerAndResets ... System.NullReferenceException ... and most of the power up manager tests failed" | Explained that `PowerUpItem` has `[RequireComponent(typeof(Collider2D))]`, and Unity can't add an abstract `Collider2D` itself, so `AddComponent<PowerUpItem>()` returned `null`. Changed the three places that build a test item to `new GameObject("Item", typeof(BoxCollider2D))` | Re-ran the tests and committed them with the speed boost wiring (`c25baa7`) |

## Tests the AI wrote

| File | Tests | What they check |
| --- | --- | --- |
| `EffectTestsTL3.cs` | 9 | Magnet: duration, no stacking, sets the pickup radius, saves and restores the old radius, leaves speed and health alone. Shield: permanent, heals on every pickup, no snapshot |
| `PowerUpManagerTests.cs` | 16 | Speed Boost stacking to 3 and expiring back to 1x, repeat pickups resetting the timer, Magnet and Speed Boost expiring separately, Shield healing with no timer, the `IPowerUpSpawner` event and its error handling, and pickups with no player |
| `PlayerPowerUpTargetTests.cs` | 7 | `Heal` reaching TL6's real `PlayerHealth`, the speed multiplier reaching the controller, and a full pickup-to-expiry run through the manager |
| `FakePlayerController.cs` | none | A stand-in for TL6's `PlayerControllerTL6` that records the multipliers it receives, so the tests don't need a Rigidbody, input, or state machine |

The tests call `manager.Tick(seconds)` instead of waiting for real time, so timer tests run instantly. Tests that trigger an intentional error declare it with `LogAssert.Expect` so Unity doesn't count the log as a failure.

## Issues found

| Issue | How it was found | Status |
| --- | --- | --- |
| The AI's cleanup of `Apply()` removed the 2.5x cap, so a misconfigured `MaxStacks` of 10 gave 6.0x | My existing test `Apply_MisconfiguredMaxStacks_StillCapsAt2_5` | Fixed with a separate `MaxMultiplier` cap; the test comment records the bug |
| The AI's new tests created `PowerUpItem` without a collider, so most pickup tests threw `NullReferenceException` | Running the new tests in the Test Runner | Fixed by adding a `BoxCollider2D` first |
| The AI could not compile or run any test itself, because Unity had the project open | The AI said so in both sessions | Every result in this log comes from my runs in Unity |

## How AI output was verified

- **Ran every test in Unity's Test Runner** (PlayMode) after each AI change, and pasted failures back instead of accepting the AI's word that the code worked.
- **Relied on tests written before the AI change:** the 2.5x cap bug in the AI's own code was caught by a test that already existed, which is why I kept the boundary tests.
- **Checked the failure explanations against the code:** `PowerUpItem` does require a `Collider2D`, and the tests that never create an item were the ones that passed.
- **Reviewed the test files before committing** them in `c25baa7`.

## Reflection

The AI was fast at covering the parts of TL3 that had no tests, and it matched the style of my existing tests. It also made mistakes it could not see, because it could not run Unity: once by removing a check it thought was redundant, and once by assuming Unity would add a collider that it can't. Both were caught by running the tests, which is the main thing I took from this: AI-written code and AI-written tests both have to be run, not just read. I am responsible for the final tests.
