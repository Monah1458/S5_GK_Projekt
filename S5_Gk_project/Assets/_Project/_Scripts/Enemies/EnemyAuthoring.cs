using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class EnemyAuthoring : MonoBehaviour
{
    [Header("Enemy Stats")]
    public float moveSpeed = 2f;
    public float maxHealth = 100f;
}

// The Baker runs at runtime to convert GameObject data to ECS data
public class EnemyBaker : Baker<EnemyAuthoring>
{
    public override void Bake(EnemyAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        AddComponent(entity, new EnemyData
        {
            MoveSpeed = authoring.moveSpeed,
            Health = authoring.maxHealth
        });

        // THIS LINE IS CRUCIAL
        AddComponent<EnemyTag>(entity);
    }
}

// Pure ECS Data Struct
public struct EnemyData : IComponentData
{
    public float MoveSpeed;
    public float Health;
}

// Tag component (used for fast querying without data overhead)
public struct EnemyTag : IComponentData { }