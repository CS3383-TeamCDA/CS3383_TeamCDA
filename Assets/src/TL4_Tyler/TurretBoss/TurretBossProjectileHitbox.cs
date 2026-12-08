using EscapeThe90s.Contracts;
using UnityEngine;

/// <summary>Routes damage from the articulated sprite colliders to the boss controller.</summary>
public sealed class TurretBossProjectileHitbox : MonoBehaviour, IEnemyDamageable
{
    private TurretBossController boss;

    internal void Bind(TurretBossController controller) { boss = controller; }

    public bool TakeDamage(int amount) { return boss != null && boss.TakeDamage(amount); }
}
