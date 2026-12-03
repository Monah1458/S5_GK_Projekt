// GridAuthoring.cs
using Unity.Entities;
using Unity.Collections;
using UnityEngine;

public class GridAuthoring : MonoBehaviour
{
    public int width = 100;
    public int height = 100;
}

public class GridBaker : Baker<GridAuthoring>
{
    public override void Bake(GridAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);
        AddComponent<GridSingleton>(entity);
        AddComponent(entity, new GridData
        {
            Width = authoring.width,
            Height = authoring.height,
            CellSize = 1f,
            Occupancy = new NativeArray<bool>(authoring.width * authoring.height, Allocator.Persistent)
        });
    }
}