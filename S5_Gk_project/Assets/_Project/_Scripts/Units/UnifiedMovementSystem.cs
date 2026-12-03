using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
public partial struct UnifiedMovementSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float dt = SystemAPI.Time.DeltaTime;

        if (SystemAPI.HasSingleton<GridData>())
        {
            var grid = SystemAPI.GetSingleton<GridData>();

            new EnemyFlowFieldJob
            {
                DeltaTime = dt,
                FlowField = grid.FlowField,
                GridWidth = grid.Width,
                GridHeight = grid.Height,
                CellSize = grid.CellSize,
                StopRange = 3f
            }.ScheduleParallel();

            new PlayerMoveJob { DeltaTime = dt }.ScheduleParallel();
        }
    }
}

// --- UPDATED PLAYER MOVEMENT JOB ---
[BurstCompile]
public partial struct PlayerMoveJob : IJobEntity
{
    public float DeltaTime;

    void Execute(ref LocalTransform transform, in MovementData moveData, in MoveOrder moveOrder, DynamicBuffer<PathWaypoint> path)
    {
        if (path.Length == 0) return;

        float3 targetPos = path[0].Position;
        targetPos.y = transform.Position.y;
        float3 dir = targetPos - transform.Position;
        float dist = math.length(dir);

        if (dist < 1f)
        {
            // Reached the waypoint, remove it so we move to the next one
            path.RemoveAt(0);
        }
        else
        {
            // Move towards the current waypoint
            float3 normDir = math.normalize(dir);
            transform.Position += normDir * moveData.Speed * DeltaTime;
            transform.Rotation = quaternion.LookRotationSafe(normDir, math.up());
        }
    }
}

// --- ENEMY MOVEMENT JOB ---
[BurstCompile]
public partial struct EnemyFlowFieldJob : IJobEntity
{
    public float DeltaTime;
    [ReadOnly] public NativeArray<float2> FlowField;
    public int GridWidth;
    public int GridHeight;
    public float CellSize;
    public float StopRange;

    void Execute(ref LocalTransform transform, in MovementData moveData, in EnemyFaction enemyFaction)
    {
        int gridX = (int)math.floor(transform.Position.x / CellSize) + GridWidth / 2;
        int gridY = (int)math.floor(transform.Position.z / CellSize) + GridHeight / 2;

        gridX = math.clamp(gridX, 0, GridWidth - 1);
        gridY = math.clamp(gridY, 0, GridHeight - 1);

        int index = gridX * GridHeight + gridY;
        if (index < 0 || index >= FlowField.Length) return;

        float2 flowDirection = FlowField[index];

        if (math.lengthsq(flowDirection) > 0.01f)
        {
            float3 moveDirection = new float3(flowDirection.x, 0, flowDirection.y);
            transform.Position += moveDirection * moveData.Speed * DeltaTime;
            transform.Rotation = quaternion.LookRotationSafe(moveDirection, math.up());
        }
    }
}