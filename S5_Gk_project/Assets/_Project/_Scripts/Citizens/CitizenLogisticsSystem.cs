using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;
using Unity.Jobs;

public partial struct CitizenLogisticsSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
        var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);

        var resourceLookup = SystemAPI.GetComponentLookup<ResourceNodeData>(false);
        var treeTransformLookup = SystemAPI.GetComponentLookup<LocalToWorld>(true);

        new CitizenStateMachineJob
        {
            DeltaTime = SystemAPI.Time.DeltaTime,
            ResourceLookup = resourceLookup,
            TreeTransformLookup = treeTransformLookup,
            Ecb = ecb.AsParallelWriter(),
            DropoffPosition = float3.zero
        }.ScheduleParallel();
    }
}

[BurstCompile]
public partial struct CitizenStateMachineJob : IJobEntity
{
    public float DeltaTime;
    [NativeDisableParallelForRestriction] public ComponentLookup<ResourceNodeData> ResourceLookup;
    [ReadOnly] public ComponentLookup<LocalToWorld> TreeTransformLookup;
    public EntityCommandBuffer.ParallelWriter Ecb;
    public float3 DropoffPosition;

    void Execute(ref CitizenData citizen, ref LocalTransform transform, Entity entity, DynamicBuffer<PathWaypoint> path, ref PathRequest request)
    {
        switch (citizen.State)
        {
            case CitizenState.Idle:
                break;

            case CitizenState.MovingToResource:
                if (citizen.TargetResource == Entity.Null || !ResourceLookup.HasComponent(citizen.TargetResource))
                {
                    citizen.TargetResource = Entity.Null;
                    citizen.State = CitizenState.Idle;
                    path.Clear();
                    break;
                }

                float3 targetPos = TreeTransformLookup[citizen.TargetResource].Position;
                float distToTree = math.distance(transform.Position, targetPos);

                if (distToTree <= 1.5f)
                {
                    citizen.State = CitizenState.Gathering;
                    path.Clear();
                }
                else
                {
                    if (path.Length == 0)
                    {
                        request.StartPos = transform.Position;
                        request.EndPos = targetPos;
                    }
                    else
                    {
                        float3 waypointPos = path[0].Position;
                        waypointPos.y = transform.Position.y;
                        float3 dir = waypointPos - transform.Position;
                        float dist = math.length(dir);

                        if (dist < 1f)
                        {
                            path.RemoveAt(0); 
                        }
                        else
                        {
                            float3 normDir = math.normalize(dir);
                            transform.Position += normDir * citizen.MoveSpeed * DeltaTime;
                            transform.Rotation = quaternion.LookRotationSafe(normDir, math.up());
                        }
                    }
                }
                break;

            case CitizenState.Gathering:
                if (!ResourceLookup.HasComponent(citizen.TargetResource))
                {
                    citizen.TargetResource = Entity.Null;
                    citizen.State = CitizenState.Idle;
                    break;
                }

                var node = ResourceLookup[citizen.TargetResource];
                citizen.GatherTimer += DeltaTime;

                if (citizen.GatherTimer >= citizen.GatherSpeed)
                {
                    citizen.GatherTimer = 0f;
                    node.AmountAvailable--;
                    citizen.CurrentLoad++;
                    ResourceLookup[citizen.TargetResource] = node;

                    if (citizen.CurrentLoad >= citizen.CarryCapacity || node.AmountAvailable <= 0)
                    {
                        citizen.State = CitizenState.ReturningToDropoff;
                        path.Clear();

                        if (node.AmountAvailable <= 0)
                        {
                            Ecb.DestroyEntity(entity.Index, citizen.TargetResource);
                            citizen.TargetResource = Entity.Null;
                        }
                    }
                }
                break;

            case CitizenState.ReturningToDropoff:
                float distToDropoff = math.distance(transform.Position, DropoffPosition);

                if (distToDropoff <= 2f)
                {
                    Entity eventEntity = Ecb.CreateEntity(entity.Index);
                    Ecb.AddComponent(entity.Index, eventEntity, new ResourceGainedEvent { Amount = citizen.CurrentLoad });

                    citizen.CurrentLoad = 0;
                    path.Clear();

                    if (citizen.TargetResource != Entity.Null)
                        citizen.State = CitizenState.MovingToResource;
                    else
                        citizen.State = CitizenState.Idle;
                }
                else
                {
                    if (path.Length == 0)
                    {
                        request.StartPos = transform.Position;
                        request.EndPos = DropoffPosition;
                    }
                    else
                    {
                        float3 waypointPos = path[0].Position;
                        float3 dir = waypointPos - transform.Position;
                        float dist = math.length(dir);

                        if (dist < 1f)
                        {
                            path.RemoveAt(0);
                        }
                        else
                        {
                            float3 normDir = math.normalize(dir);
                            transform.Position += normDir * citizen.MoveSpeed * DeltaTime;
                            transform.Rotation = quaternion.LookRotationSafe(normDir, math.up());
                        }
                    }
                }
                break;
        }
    }
}