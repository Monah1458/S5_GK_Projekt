using Unity.Entities;
using Unity.Mathematics;

// --- FACTIONS ---
public struct PlayerFaction : IComponentData { }
public struct EnemyFaction : IComponentData { }

// --- SHARED STATS ---
public struct HealthData : IComponentData
{
    public float Current;
    public float Max;
}

public struct MovementData : IComponentData
{
    public float Speed;
}

public struct CombatStats : IComponentData
{
    public float Damage;
    public float Range;
    public float AttackCooldown;
    public float CurrentCooldown;
}

// --- COMMANDS ---
public struct MoveOrder : IComponentData
{
    public float3 Destination;
}

public struct IsSelected : IComponentData { } // Tag for UI selection