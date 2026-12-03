using Unity.Entities;
using Unity.Collections;
using Unity.Mathematics;

public struct GridData : IComponentData
{
    public int Width;
    public int Height;
    public float CellSize;

    // Existing
    public NativeArray<bool> Occupancy;

    // NEW: Flow Field Data
    public NativeArray<byte> CostField;
    public NativeArray<ushort> IntegrationField;
    public NativeArray<float2> FlowField;
}

public struct GridSingleton : IComponentData { }

// Tag to trigger a flow field update
public struct NeedsFlowFieldUpdate : IComponentData { }

public struct BuildingGridData : IComponentData
{
    public int2 GridOrigin;
    public int2 Size;
    public float Health;
}