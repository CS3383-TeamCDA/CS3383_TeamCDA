# PlayerProjectile Prefab

**Project:** Escape the 90s  
**Owner:** TL6 – Player Controller & Side-Scrolling

## Overview

The `PlayerProjectile` prefab represents a bullet fired by the player. It travels in the player's aiming direction, damages enemies on contact, and is destroyed when it hits an enemy, hits the ground, or reaches its maximum lifetime. It is instantiated at runtime by the player's shooting system rather than placed manually in a scene.

## Components and configuration

| Component | Purpose |
| --- | --- |
| `PlayerProjectile` | Initializes projectile movement, handles damage and impact, and controls its lifetime. |
| `Rigidbody2D` | Moves the projectile using its linear velocity. |
| `Collider2D` | Detects impacts with enemies and level geometry through trigger collisions. |
| `SpriteRenderer` (or visual child) | Displays the projectile. |

For a straight-moving projectile, configure the Rigidbody2D with zero gravity and use a trigger collider. Verify that the projectile's collision layer can interact with the Ground layer and enemy colliders in the Physics 2D collision matrix. Continuous collision detection may help with fast projectiles if collisions are missed.

## Configurable values

| Field | Default | Purpose |
| --- | --- | --- |
| `_speed` | `30f` | Projectile movement speed in Unity units per second. |
| `_lifetime` | `3f` | Maximum time in seconds before the projectile is destroyed. |
| `_baseDamage` | `10` | Default amount of damage dealt to an enemy. |
| `_rb` | Assigned Rigidbody2D | Physics component used to move the projectile. |

These are the previously discussed script defaults; individual prefab Inspector values may override them.

## Usage

1. Locate the `PlayerProjectile` prefab in the Project window.
2. Assign it to the projectile reference on the player's shooting component.
3. Ensure the player's visual/weapon system supplies a valid muzzle position and aiming direction.
4. Enter Play Mode and fire the weapon. The shooting system should instantiate the prefab at the muzzle and initialize it using the current aim direction.

The following illustrates the basic integration (adapt variable names to the calling script):

```csharp
PlayerProjectile projectile = Instantiate(
    projectilePrefab, muzzlePosition, Quaternion.identity);
projectile.Initialize(aimDirection);
```

The projectile normalizes the supplied direction before setting its velocity, so diagonal shots do not travel faster than horizontal shots. Its visual rotation follows its direction of travel. An initialization overload supports bonus damage when the shooting system needs to apply damage modifiers.

## Runtime behavior

1. The shooting system creates a projectile at the weapon muzzle.
2. `Initialize` sets its direction, velocity, and applicable damage.
3. The projectile travels until an impact or its lifetime expires.
4. On an enemy impact, the projectile uses the `IEnemyDamageable` contract to apply damage without depending directly on a particular enemy implementation.
5. The `_hasImpacted` guard prevents repeated impact processing before destruction.
6. Ground impacts and lifetime expiration remove the projectile from the scene.

## Integration requirements

- The shooting component must reference the correct projectile prefab.
- The prefab must have a valid Rigidbody2D and a suitable trigger collider.
- Enemy objects must expose `IEnemyDamageable` in a location the projectile's collision handler can resolve.
- Ground objects must use the layer expected by the projectile's impact logic.
- The collision matrix must allow the intended interactions while avoiding unintended collisions with the player.
- Call `Initialize` after instantiation; do not depend on an uninitialized projectile to move correctly.

## Testing checklist

- [ ] Fire horizontally, vertically, and diagonally; check direction and consistent speed.
- [ ] Hit an enemy and verify that the expected damage is applied once.
- [ ] Fire with a damage bonus and verify the resulting damage.
- [ ] Fire at a ground collider and verify that the projectile is removed.
- [ ] Fire into empty space and verify that the projectile disappears after its configured lifetime.
- [ ] Verify that firing does not damage the player or immediately destroy the projectile against the player collider.
- [ ] Check that the projectile visually aligns with its travel direction.

## Troubleshooting

| Issue | What to check |
| --- | --- |
| Projectile does not appear | Prefab reference, muzzle position, and whether the shooting system is instantiating it. |
| Projectile appears but does not move | Rigidbody2D reference and whether `Initialize` receives a valid, nonzero direction. |
| Projectile falls | Rigidbody2D gravity scale. |
| Projectile passes through enemies or terrain | Trigger configuration, collision layers, collision matrix, and collision detection settings. |
| Enemy takes no damage | Verify the enemy's `IEnemyDamageable` implementation and how the collision handler locates it. |
| Projectile appears inside the player | Muzzle placement and player/projectile collision filtering. |

## Player-facing design

The projectile communicates the shooting mechanic visually: it originates from the weapon, follows the aim direction, and disappears when it impacts a target or obstacle. Enemy health changes or hit feedback help communicate that a shot was successful, where those systems provide such feedback.

A proposed introductory encounter would place a visible, isolated enemy or damageable target in an unobstructed area. The player can safely experiment with aiming and firing before encountering more difficult enemies. A nearby wall can also demonstrate that projectiles do not pass through solid terrain. This is a suggested teaching setup, not a claim about current level placement.
