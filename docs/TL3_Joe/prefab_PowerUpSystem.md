# Power-Up System

★★★★★ (1999 reviews)

**Author:** Joe Davitt

**Price:** $4.99

**Version:** 1.0

**Description:** This prefab adds collectible power-ups to a 2D side-scroller. Drop it into a scene, tag your player, and you can spawn Speed Boost, Magnet and Shield pickups from any script with one line of code. Timed power-ups stack, count down on their own, and put the player's stats back exactly how they were when they run out.

This Power-Up System asset includes the following:

- **PowerUpSystem prefab:** holds the `PowerUpManager` with all three power-ups already assigned.
- **Pickup prefabs:** `SpeedBoostPickup`, `MagnetPickup` and `ShieldPickup`, each with a sprite and a trigger collider.
- **PowerUpManager script:** spawns pickups, applies effects, runs the timers and pulls nearby pickups toward the player.
- **PowerUpEffect scripts:** an abstract base class plus `SpeedBoostEffect`, `MagnetEffect` and `ShieldEffect`.
- **PlayerPowerUpTarget script:** the adapter that connects power-ups to the player's speed, health and pickup radius.
- **PowerUpDefinition assets:** one ScriptableObject per power-up that links its type to its pickup prefab.

**Features:**

- Spawn any power-up with one line of code:
  ```csharp
  powerUpManager.SpawnPowerUp(position, PowerUpType.SpeedBoost);
  ```
- **Speed Boost:** 1.5x speed per pickup, stacking to 2.5x, for 6 seconds.
- **Magnet:** raises the pickup radius from 1.5 to 6 units for 8 seconds, so nearby pickups fly to the player.
- **Shield:** heals the player 25 health instantly.
- When a power-up expires, the stat it changed goes back to its old value, even when several are active at once.
- An `OnPowerUpCollected` event, so a HUD or other script can react to every pickup.
- Adding a new power-up only takes one new `PowerUpEffect` subclass. The manager doesn't change.

**Setup Instructions:**

1. Drag the `PowerUpSystem` prefab (`Assets/prefabs/TL3_Joe/PowerUps/`) into the scene.
2. Tag your player `Player`, give it a 2D collider, and add the `PlayerPowerUpTarget` script to it.
3. Call `SpawnPowerUp` on the `PowerUpManager` to place pickups in the level.
4. Test in Play mode: run into a pickup and watch the player speed up, heal, or pull in nearby pickups.

**Requirements:** Unity 6000.6.0f1 or later
