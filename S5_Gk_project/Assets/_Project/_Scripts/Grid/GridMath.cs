using Unity.Entities;
using Unity.Mathematics;

public static class GridMath
{
    public static int2 WorldToGrid(float3 worldPos, int2 size, GridData grid)
    {
        int offsetX = grid.Width / 2;
        int offsetY = grid.Height / 2;

        // CHANGED: Use math.round instead of math.floor
        int originX = (int)math.round(worldPos.x - (size.x / 2.0f)) + offsetX;
        int originY = (int)math.round(worldPos.z - (size.y / 2.0f)) + offsetY;

        return new int2(originX, originY);
    }

    public static bool CanPlace(EntityManager em, float3 worldPosition, int2 size)
    {
        var gridQuery = em.CreateEntityQuery(typeof(GridData));
        if (gridQuery.IsEmpty) return false;

        var grid = gridQuery.GetSingleton<GridData>();
        int2 origin = WorldToGrid(worldPosition, size, grid);

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                int gridX = origin.x + x;
                int gridY = origin.y + y;

                if (gridX < 0 || gridX >= grid.Width || gridY < 0 || gridY >= grid.Height)
                    return false;

                int index = gridX * grid.Height + gridY;
                if (grid.Occupancy[index]) return false;
            }
        }
        return true;
    }

    public static void OccupyGrid(EntityManager em, float3 worldPosition, int2 size, bool state)
    {
        var gridQuery = em.CreateEntityQuery(typeof(GridData));
        if (gridQuery.IsEmpty) return;

        var grid = gridQuery.GetSingleton<GridData>();
        int2 origin = WorldToGrid(worldPosition, size, grid);

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                int index = (origin.x + x) * grid.Height + (origin.y + y);
                if (index >= 0 && index < grid.Occupancy.Length)
                {
                    grid.Occupancy[index] = state;
                }
            }
        }
    }
}