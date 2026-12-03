using Unity.Burst;
using Unity.Collections; // Required for [ReadOnly]
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
public partial struct EnemyMovementSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.HasSingleton<GridData>()) return;

        var grid = SystemAPI.GetSingleton<GridData>();
        float deltaTime = SystemAPI.Time.DeltaTime;

        new EnemyMoveJob
        {
            DeltaTime = deltaTime,
            FlowField = grid.FlowField,
            GridWidth = grid.Width,
            GridHeight = grid.Height,
            CellSize = grid.CellSize,
            StopRange = 3f
        }.ScheduleParallel();
    }
}

[BurstCompile]
public partial struct EnemyMoveJob : IJobEntity
{
    public float DeltaTime;

    // --- THE FIX IS HERE ---
    [ReadOnly] public NativeArray<float2> FlowField;
    // -----------------------

    public int GridWidth;
    public int GridHeight;
    public float CellSize;
    public float StopRange;

    void Execute(ref LocalTransform transform, in EnemyData data)
    {
        // Convert world position to grid cell
        int gridX = (int)math.floor(transform.Position.x / CellSize) + GridWidth / 2;
        int gridY = (int)math.floor(transform.Position.z / CellSize) + GridHeight / 2;

        // Clamp to grid bounds
        gridX = math.clamp(gridX, 0, GridWidth - 1);
        gridY = math.clamp(gridY, 0, GridHeight - 1);

        int index = gridX * GridHeight + gridY;
        float2 flowDirection = FlowField[index];

        // Debugging: Uncomment this if they still don't move
        // if (Time.frameCount % 60 == 0) 
        //     UnityEngine.Debug.Log($"Enemy at {transform.Position}, Grid: {gridX},{gridY}, Dir: {flowDirection}");

        if (math.lengthsq(flowDirection) > 0.01f)
        {
            float3 moveDirection = new float3(flowDirection.x, 0, flowDirection.y);
            transform.Position += moveDirection * data.MoveSpeed * DeltaTime;
            transform.Rotation = quaternion.LookRotationSafe(moveDirection, math.up());
        }
    }
}