using Unity.Entities;
using Unity.Mathematics;

// The State Machine
public enum CitizenState
{
    Idle,
    MovingToResource,
    Gathering,
    ReturningToDropoff
}

public struct CitizenData : IComponentData
{
    public CitizenState State;
    public float MoveSpeed;
    public float GatherSpeed;
    public float GatherTimer;
    public int CarryCapacity;
    public int CurrentLoad;

    public Entity TargetResource;
    public float3 DropoffPosition;
}

//  tag 
public struct CitizenTag : IComponentData { }
public struct CitizenPrefabTag : IComponentData { }

public struct ResourceNodeData : IComponentData
{
    public int AmountAvailable;
}

public struct ResourceGainedEvent : IComponentData
{
    public int Amount; 
}