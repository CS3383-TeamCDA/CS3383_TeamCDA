# AI Interaction Log

**Project:** Escape the 90s  
**Author:** Matteo Coppola (TL6)  
**Period:** October–November 2026  
**AI tool:** OpenAI ChatGPT

## Overview

ChatGPT was used primarily as a Unity and C# programming tutor to help with architecture, debugging, implementation suggestions, unit tests, and asset integration. In some interactions, it also provided example code or generated sprite artwork. I used the suggestions in the context of our existing project rather than treating AI output as a substitute for understanding the code.

This is a retrospective, high-level summary of major interactions, not a verbatim transcript. Prompts below are paraphrased. Where the exact change, output, or verification is not established in the available conversation history, it is marked for review before submission.

## Development interactions

### 1\. Player prefab and input architecture

**Approximate period:** Late October–early November

* **Prompt:** How should I structure player movement and input so keyboard, controller, and touch controls can eventually use the same system?
* **AI output:** Explained Unity's Input System, input handlers, separation of responsibilities, and device-independent input actions. Helped diagnose duplicate `PlayerInput` warnings.
* **Changes/application:** Used a centralized input manager with one `PlayerInput` and separate handlers for gameplay input, including `PlayerMovementInputHandler`. Controller and touch support were design goals rather than confirmed completed features.
* **Verification/learning:** The duplicate-input issue was resolved during integration. Learned why input collection should be separated from gameplay behavior and why multiple input components can create device-pairing problems.

### 2\. Player movement and State pattern

**Approximate period:** Early–mid November

* **Prompt:** How can I organize running, jumping, and dashing without putting all movement behavior in one controller?
* **AI output:** Explained the State pattern, state transitions, inheritance, and the responsibilities of a player controller and state manager. Provided implementation guidance and example code.
* **Changes/application:** Adapted the approach to `PlayerControllerTL6`, `PlayerStateManager`, `MovementState`, `RunningState`, `JumpingState`, and `DashingState`. Movement behavior was integrated with our existing Rigidbody2D-based controller.
* **Verification/learning:** Movement was exercised in Unity during development. Learned how polymorphism and separate state classes reduce the need for large conditional blocks and make additional movement states easier to introduce.

### 3\. Jumping, gravity, and movement tuning

**Approximate period:** November

* **Prompt:** How can I make jumping and airborne movement feel less floaty, and why is my ground detection not working?
* **AI output:** Explained Rigidbody2D gravity, acceleration/deceleration, variable jump behavior, collider-based ground checks, and layer masks.
* **Changes/application:** Added air acceleration/deceleration and jump-held input handling. Investigated the ground-layer configuration and corrected integration issues affecting grounded behavior.
* **Verification/learning:** Tested movement and animation behavior in Unity. Learned that physics and layer configuration can cause apparent code or animation bugs even when the underlying logic is correct.

### 4\. Dash implementation and regression testing

**Approximate period:** November

* **Prompt:** How should I implement dashing within the existing state machine, restrict air dashes, and test the behavior?
* **AI output:** Suggested dash enter/exit logic, temporary gravity changes, cooldowns, air-dash restrictions, and NUnit test cases.
* **Changes/application:** Integrated dash behavior into the movement architecture, including one air dash and a cooldown. Added tests for dash behavior, including `DashRestoresCustomGravityOnExit`.
* **Verification/learning:** Dash tests passed during development, and the dash was tested in Unity. Learned why temporary state-specific physics changes must be restored on exit and why testing a non-default gravity value can detect hard-coded reset bugs.

### 5\. Player health and unit tests

**Approximate period:** November 12–17

* **Prompt:** How should player health, healing, maximum-health changes, death events, and unit tests work?
* **AI output:** Reviewed health logic and suggested boundary checks, event notifications, and NUnit tests for damage, healing, and health limits.
* **Changes/application:** Implemented health behavior through `PlayerHealth` and `IPlayerHealth`. Used private health data and controlled methods to prevent invalid health values. Revised `ResetMaxHealth()` to restore the default maximum, refill current health, and notify listeners through `OnHealthChanged`.
* **Verification/learning:** Health tests passed during development. Example tests include `PlayerStartsAtMaxHealth`, `TakingDamageReducesHealth`, and `DamageCannotReduceHealthBelowZero`. Learned how boundary testing and encapsulation protect gameplay invariants.

### 6\. Contracts, events, and team integration

**Approximate period:** November 12–17

* **Prompt:** How do contracts work, and how can other teammates interact with my player without directly depending on its implementation?
* **AI output:** Explained interfaces, dependency separation, service registration, event subscriptions, and assembly-definition dependency issues.
* **Changes/application:** Used contracts such as `IPlayerHealth` and `IPlayerControllerTL6`, registered player health with the team's service infrastructure, and integrated player health/death notifications with the event-based architecture. Addressed circular assembly dependencies.
* **Verification/learning:** Integrated these systems with the team project and reviewed the relevant dependencies. Learned how contracts and events reduce coupling and allow teammates to interact with a feature without knowing its internal implementation.

### 7\. Camera and player spawning

**Approximate period:** November

* **Prompt:** How can the camera follow the correct player when the player is spawned dynamically?
* **AI output:** Discussed event-based binding and initialization/subscription order.
* **Changes/application:** Used the player-spawn event to bind the camera to the spawned player and ensured the camera subscribed before the spawn notification.
* **Verification/learning:** Camera binding was exercised during player integration. Learned why initialization order matters when objects communicate through events.

### 8\. Player artwork and animation integration

**Approximate period:** November 12–26

* **Prompt:** How do I integrate idle, run, jump, and dash animations with my controller, and replace inconsistent sprite frames?
* **AI output:** Explained Animator parameters, transitions, sprite slicing, pixels per unit, pivots, and SpriteRenderer animation bindings. Generated replacement animation sprite artwork based on provided references, with requests for consistent frame dimensions and separate arms.
* **Changes/application:** Integrated the TwoHandedHero visual rig with the player. Added movement-related animations and replaced or experimented with run animation frames. Corrected duplicate SpriteRenderer bindings and investigated vertical sprite displacement.
* **Verification/learning:** Tested the animations visually in Unity; dash animation worked. The replacement run animation still needed refinement. Learned how inconsistent pivots, frame sizes, and renderer bindings cause visual jumps. Generated artwork should be attributed separately wherever retained in the project.

### 9\. Aiming, shooting, and weapon audio

**Approximate period:** November 18–26

* **Prompt:** How can I integrate the existing weapon rig with the player and add a sound when firing?
* **AI output:** Provided guidance on shooting integration and Unity's `AudioSource`/`AudioClip` APIs, including playing a sound when a shot occurs.
* **Changes/application:** Worked on integrating the weapon/aiming system with the player and added firing audio. Also discussed the copyright implications of using a sound from an existing commercial game for the course's copyright exercise.
* **Verification/learning:** Confirmed in conversation that firing audio worked. Learned how to trigger sound from gameplay logic and distinguish audio integration from permission to reuse an asset. The exact sound source, license, and attribution must be recorded separately from this AI citation.

### 10\. Crouching and player collider adjustments

**Approximate period:** November 26

* **Prompt:** How should I add crouching to the state machine and adjust the capsule collider to match the player sprite?
* **AI output:** Discussed integrating crouching as a movement state, changing collider dimensions and offsets, and keeping collider behavior consistent with the character's movement.
* **Changes/application:** Worked on crouching and investigated how changes to the standing capsule collider affect crouch behavior.
* **Verification/learning:** Learned that changing collider height without accounting for its offset can move the bottom of the collider and affect ground detection. Final implementation and tests should be checked against the current repository before marking this feature complete.

## AI attribution

OpenAI. (2026). *ChatGPT* \[Large language model]. https://chatgpt.com/

ChatGPT was used through interactive text and code discussions, debugging guidance, test suggestions, and image-generation requests. The entries above summarize the prompts, outputs, and how the assistance was applied. This retrospective log was itself drafted with ChatGPT from available project conversations on November 29, 2026.

