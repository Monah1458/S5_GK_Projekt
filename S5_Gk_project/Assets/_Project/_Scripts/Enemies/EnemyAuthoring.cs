using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class EnemyAuthoring : MonoBehaviour
{
    public float moveSpeed = 2f;
    public float maxHealth = 100f;
    public float damage = 10f;
    public float attackRange = 2f;
}

public class EnemyBaker : Baker<EnemyAuthoring>
{
    public override void Bake(EnemyAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        // 1. Faction Tag
        AddComponent<EnemyFaction>(entity);

        // 2. Shared Components
        AddComponent(entity, new HealthData { Current = authoring.maxHealth, Max = authoring.maxHealth });
        AddComponent(entity, new MovementData { Speed = authoring.moveSpeed });
        AddComponent(entity, new CombatStats
        {
            Damage = authoring.damage,
            Range = authoring.attackRange,
            AttackCooldown = 1f,
            CurrentCooldown = 0f
        });
    }
}