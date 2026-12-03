using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class BuildingAuthoring : MonoBehaviour
{
    public int width = 1;
    public int height = 1;
    public float maxHealth = 1000f;
}

public class BuildingBaker : Baker<BuildingAuthoring>
{
    public override void Bake(BuildingAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);

        // USE BuildingGridData HERE
        AddComponent(entity, new BuildingGridData
        {
            Size = new int2(authoring.width, authoring.height),
            Health = authoring.maxHealth,
            GridOrigin = int2.zero
        });
    }
}