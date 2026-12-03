using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class PlayerUnitAuthoring : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float maxHealth = 100f;
    public float damage = 20f;
    public float attackRange = 8f;
    public float attackCooldown = 1f;
}

public class PlayerUnitBaker : Baker<PlayerUnitAuthoring>
{
    public override void Bake(PlayerUnitAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent<PlayerFaction>(entity);

        AddComponent(entity, new HealthData { Current = authoring.maxHealth, Max = authoring.maxHealth });
        AddComponent(entity, new MovementData { Speed = authoring.moveSpeed });
        AddComponent(entity, new CombatStats
        {
            Damage = authoring.damage,
            Range = authoring.attackRange,
            AttackCooldown = authoring.attackCooldown,
            CurrentCooldown = 0f
        });

        AddComponent<PathRequest>(entity);
        AddBuffer<PathWaypoint>(entity);
    }
}