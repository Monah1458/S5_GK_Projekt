using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public partial struct CitizenJobAssignerSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        var treeQuery = SystemAPI.QueryBuilder().WithAll<ResourceNodeData, LocalTransform>().Build();
        
        var treeEntities = treeQuery.ToEntityArray(Allocator.TempJob);
        var treeTransforms = treeQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);

        state.Dependency = new AssignJob
        {
            TreeEntities = treeEntities,
            TreeTransforms = treeTransforms
        }.ScheduleParallel(state.Dependency);

        state.Dependency.Complete(); 
        
        treeEntities.Dispose();
        treeTransforms.Dispose();
    }
}

[BurstCompile]
public partial struct AssignJob : IJobEntity
{
    [ReadOnly] public NativeArray<Entity> TreeEntities;
    [ReadOnly] public NativeArray<LocalTransform> TreeTransforms;

    void Execute(ref CitizenData citizen, in LocalTransform transform)
    {
        if (citizen.State != CitizenState.Idle) return;
        if (TreeEntities.Length == 0) return;

        float closestDistance = float.MaxValue;
        Entity closestTree = Entity.Null;

        for (int i = 0; i < TreeEntities.Length; i++)
        {
            float dist = math.distance(transform.Position, TreeTransforms[i].Position);
            if (dist < closestDistance)
            {
                closestDistance = dist;
                closestTree = TreeEntities[i];
            }
        }

        if (closestTree != Entity.Null)
        {
            citizen.TargetResource = closestTree;
            citizen.State = CitizenState.MovingToResource;
        }
    }
}