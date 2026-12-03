using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public partial struct GridPathfindingSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.HasSingleton<GridData>()) return;
        var grid = SystemAPI.GetSingleton<GridData>();

        var ecb = new EntityCommandBuffer(Allocator.Temp);

        foreach (var (request, entity) in SystemAPI.Query<RefRO<PathRequest>>().WithEntityAccess())
        {
            int2 startCell = WorldToGrid(request.ValueRO.StartPos, grid);
            int2 endCell = WorldToGrid(request.ValueRO.EndPos, grid);

            startCell = GetClosestWalkableCell(startCell, grid);
            endCell = GetClosestWalkableCell(endCell, grid);

            var path = FindPath(startCell, endCell, grid);

            DynamicBuffer<PathWaypoint> waypoints;
            if (state.EntityManager.HasBuffer<PathWaypoint>(entity))
                waypoints = state.EntityManager.GetBuffer<PathWaypoint>(entity);
            else
                waypoints = state.EntityManager.AddBuffer<PathWaypoint>(entity);

            waypoints.Clear();

            for (int i = 0; i < path.Length; i++)
            {
                float3 worldPos = GridToWorld(path[i], grid);
                waypoints.Add(new PathWaypoint { Position = worldPos });
            }

            path.Dispose();
            ecb.RemoveComponent<PathRequest>(entity);
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }

    private int2 WorldToGrid(float3 pos, GridData grid)
    {
        return new int2(
            (int)math.floor(pos.x) + grid.Width / 2,
            (int)math.floor(pos.z) + grid.Height / 2
        );
    }

    private float3 GridToWorld(int2 cell, GridData grid)
    {
        return new float3(
            cell.x - grid.Width / 2 + 0.5f,
            1f, // FIX: Force Y to 1 so workers don't sink
            cell.y - grid.Height / 2 + 0.5f
        );
    }

    private bool IsWalkable(int2 cell, GridData grid)
    {
        if (cell.x < 0 || cell.x >= grid.Width || cell.y < 0 || cell.y >= grid.Height) return false;
        return !grid.Occupancy[cell.x * grid.Height + cell.y];
    }

    private int2 GetClosestWalkableCell(int2 cell, GridData grid)
    {
        if (IsWalkable(cell, grid)) return cell;

        for (int r = 1; r < 10; r++)
        {
            for (int x = -r; x <= r; x++)
            {
                for (int y = -r; y <= r; y++)
                {
                    if (math.abs(x) != r && math.abs(y) != r) continue;
                    int2 testCell = cell + new int2(x, y);
                    if (IsWalkable(testCell, grid)) return testCell;
                }
            }
        }
        return cell;
    }

    private NativeList<int2> FindPath(int2 start, int2 end, GridData grid)
    {
        var path = new NativeList<int2>(Allocator.Temp);
        var queue = new NativeQueue<int2>(Allocator.Temp);
        var visited = new NativeHashMap<int2, int2>(1000, Allocator.Temp);

        queue.Enqueue(start);
        visited.Add(start, start);

        bool found = false;
        NativeArray<int2> directions = new NativeArray<int2>(4, Allocator.Temp);
        directions[0] = new int2(0, 1);
        directions[1] = new int2(1, 0);
        directions[2] = new int2(0, -1);
        directions[3] = new int2(-1, 0);

        while (queue.Count > 0)
        {
            int2 current = queue.Dequeue();
            if (current.Equals(end)) { found = true; break; }

            for (int i = 0; i < 4; i++)
            {
                int2 neighbor = current + directions[i];
                if (IsWalkable(neighbor, grid) && !visited.ContainsKey(neighbor))
                {
                    visited.Add(neighbor, current);
                    queue.Enqueue(neighbor);
                }
            }
        }

        if (found)
        {
            int2 current = end;
            while (!current.Equals(start))
            {
                path.Add(current);
                current = visited[current];
            }
            var reversedPath = new NativeList<int2>(Allocator.Temp);
            for (int i = path.Length - 1; i >= 0; i--) reversedPath.Add(path[i]);
            path.Dispose();
            return reversedPath;
        }

        return path;
    }
}