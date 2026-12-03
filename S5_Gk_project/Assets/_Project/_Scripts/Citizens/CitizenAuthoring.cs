using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;


public class CitizenAuthoring : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float gatherSpeed = 1f;
    public int carryCapacity = 10;
}

public class CitizenBaker : Baker<CitizenAuthoring>
{
    public override void Bake(CitizenAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);
        AddComponent<CitizenTag>(entity);

        AddComponent<CitizenPrefabTag>(entity);

        AddComponent(entity, new CitizenData
        {
            State = CitizenState.Idle,
            MoveSpeed = authoring.moveSpeed,
            GatherSpeed = authoring.gatherSpeed,
            CarryCapacity = authoring.carryCapacity,
            CurrentLoad = 0,
            GatherTimer = 0f
        });

        AddComponent<PathRequest>(entity);
        AddBuffer<PathWaypoint>(entity);
    }
}