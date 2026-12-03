using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public partial struct GridInitializationSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        // Create the Grid Singleton Entity
        var gridEntity = state.EntityManager.CreateEntity();
        state.EntityManager.AddComponent<GridSingleton>(gridEntity);

        int width = 100;
        int height = 100;

        var grid = new GridData
        {
            Width = width,
            Height = height,
            CellSize = 1f,
            Occupancy = new NativeArray<bool>(width * height, Allocator.Persistent),

            CostField = new NativeArray<byte>(width * height, Allocator.Persistent),
            IntegrationField = new NativeArray<ushort>(width * height, Allocator.Persistent),
            FlowField = new NativeArray<float2>(width * height, Allocator.Persistent)
        };

        for (int i = 0; i < grid.CostField.Length; i++) { grid.CostField[i] = 1; };
        // Fill the array with 'false' (meaning empty)
        for (int i = 0; i < grid.Occupancy.Length; i++)
        {
            grid.Occupancy[i] = false;
        }

        state.EntityManager.AddComponentData(gridEntity, grid);

        state.EntityManager.AddComponent<NeedsFlowFieldUpdate>(gridEntity);

        Debug.Log("✅ ECS Grid initialized successfully by System!");

        // Disable this system so it doesn't run again next frame
        state.Enabled = false;
    }

    public void OnUpdate(ref SystemState state) { }

    public void OnDestroy(ref SystemState state)
    {
        // Cleanup memory when the game stops
        var query = state.EntityManager.CreateEntityQuery(typeof(GridData));
        if (!query.IsEmpty)
        {
            var grid = query.GetSingleton<GridData>();
            if (grid.Occupancy.IsCreated) grid.Occupancy.Dispose();
        }
    }
}