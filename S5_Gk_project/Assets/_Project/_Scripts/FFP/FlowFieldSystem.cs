using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

public partial struct FlowFieldSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // Only run if an update is requested
        var query = SystemAPI.QueryBuilder().WithAll<GridData, NeedsFlowFieldUpdate>().Build();
        if (query.IsEmpty) return;

        var grid = SystemAPI.GetSingleton<GridData>();
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        // 1. COST FIELD: Update based on current building occupancy
        JobHandle costHandle = new UpdateCostFieldJob
        {
            CostField = grid.CostField,
            Occupancy = grid.Occupancy
        }.Schedule();

        // 2. INTEGRATION FIELD: Setup and initialize
        int2 targetCell = new int2(grid.Width / 2, grid.Height / 2); // Town Center at center of map

        JobHandle initHandle = new InitializeIntegrationFieldJob
        {
            IntegrationField = grid.IntegrationField,
            TargetCell = targetCell,
            Width = grid.Width,
            Height = grid.Height
        }.Schedule(costHandle);

        // Create a sequential queue for BFS
        var queue = new NativeQueue<int2>(Allocator.TempJob);
        queue.Enqueue(targetCell);

        // 3. BFS JOB
        JobHandle bfsHandle = new IntegrationFieldBFSJob
        {
            IntegrationField = grid.IntegrationField,
            CostField = grid.CostField,
            Queue = queue, // Standard NativeQueue, NOT ParallelWriter
            Width = grid.Width,
            Height = grid.Height
        }.Schedule(initHandle);

        // 4. FLOW FIELD: Calculate direction vectors
        JobHandle flowHandle = new CalculateFlowFieldJob
        {
            FlowField = grid.FlowField,
            IntegrationField = grid.IntegrationField,
            Width = grid.Width,
            Height = grid.Height
        }.Schedule(bfsHandle);

        // Force completion so we can safely dispose the queue this frame
        flowHandle.Complete();
        queue.Dispose();

        // Remove the update tag
        ecb.RemoveComponent<NeedsFlowFieldUpdate>(query.GetSingletonEntity());
        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}

// --- JOBS ---

[BurstCompile]
public partial struct UpdateCostFieldJob : IJob
{
    public NativeArray<byte> CostField;
    public NativeArray<bool> Occupancy;

    public void Execute()
    {
        for (int i = 0; i < CostField.Length; i++)
        {
            CostField[i] = (byte)(Occupancy[i] ? 255 : 1);
        }
    }
}

[BurstCompile]
public partial struct InitializeIntegrationFieldJob : IJob
{
    public NativeArray<ushort> IntegrationField;
    public int2 TargetCell;
    public int Width;
    public int Height;

    public void Execute()
    {
        for (int i = 0; i < IntegrationField.Length; i++)
        {
            IntegrationField[i] = ushort.MaxValue;
        }

        // Set the target cell cost to 0
        int targetIndex = TargetCell.x * Height + TargetCell.y;
        if (targetIndex >= 0 && targetIndex < IntegrationField.Length)
        {
            IntegrationField[targetIndex] = 0;
        }
    }
}

[BurstCompile]
public partial struct IntegrationFieldBFSJob : IJob
{
    public NativeArray<ushort> IntegrationField;
    public NativeArray<byte> CostField;
    public NativeQueue<int2> Queue;
    public int Width;
    public int Height;

    public void Execute()
    {
        while (Queue.TryDequeue(out int2 cell))
        {
            int currentIndex = cell.x * Height + cell.y;
            ushort currentCost = IntegrationField[currentIndex];

            // Check 4 neighbors
            CheckNeighbor(cell + new int2(1, 0), currentCost);
            CheckNeighbor(cell + new int2(-1, 0), currentCost);
            CheckNeighbor(cell + new int2(0, 1), currentCost);
            CheckNeighbor(cell + new int2(0, -1), currentCost);
        }
    }

    private void CheckNeighbor(int2 neighbor, ushort currentCost)
    {
        if (neighbor.x < 0 || neighbor.x >= Width || neighbor.y < 0 || neighbor.y >= Height) return;

        int neighborIndex = neighbor.x * Height + neighbor.y;
        if (CostField[neighborIndex] == 255) return; // Blocked

        ushort newCost = (ushort)(currentCost + CostField[neighborIndex]);
        if (newCost < IntegrationField[neighborIndex])
        {
            IntegrationField[neighborIndex] = newCost;
            Queue.Enqueue(neighbor);
        }
    }
}

[BurstCompile]
public partial struct CalculateFlowFieldJob : IJob
{
    public NativeArray<float2> FlowField;
    public NativeArray<ushort> IntegrationField;
    public int Width;
    public int Height;

    public void Execute()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                int index = x * Height + y;

                // If this cell is unreachable, set direction to zero
                if (IntegrationField[index] == ushort.MaxValue)
                {
                    FlowField[index] = float2.zero;
                    continue;
                }

                ushort left = GetCost(x - 1, y);
                ushort right = GetCost(x + 1, y);
                ushort down = GetCost(x, y - 1);
                ushort up = GetCost(x, y + 1);

                // Handle walls/unreachable neighbors safely
                float leftCost = (left == ushort.MaxValue) ? 10000f : left;
                float rightCost = (right == ushort.MaxValue) ? 10000f : right;
                float downCost = (down == ushort.MaxValue) ? 10000f : down;
                float upCost = (up == ushort.MaxValue) ? 10000f : up;

                // Gradient descent (find the lowest cost)
                float2 direction = new float2(leftCost - rightCost, downCost - upCost);

                FlowField[index] = math.normalizesafe(direction);
            }
        }
    }

    private ushort GetCost(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height) return ushort.MaxValue;
        return IntegrationField[x * Height + y];
    }

}