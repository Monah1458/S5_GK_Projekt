using Unity.Entities;
using Unity.Mathematics;

public struct PathRequest : IComponentData
{
    public float3 StartPos;
    public float3 EndPos;
}

// The buffer of waypoints the unit will follow
[InternalBufferCapacity(0)] 
public struct PathWaypoint : IBufferElementData
{
    public float3 Position;
}