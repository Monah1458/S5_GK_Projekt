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

    [NativeDisableParallelForRestriction]
    public ComponentLookup<ResourceNodeData> ResourceLookup;

    [ReadOnly] public ComponentLookup<LocalToWorld> TreeTransformLookup;

    public EntityCommandBuffer.ParallelWriter Ecb;
    public float3 DropoffPosition;

    void Execute(ref CitizenData citizen, ref LocalTransform transform, Entity entity)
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
                    break;
                }

                float3 targetPos = TreeTransformLookup[citizen.TargetResource].Position;
                float distToTree = math.distance(transform.Position, targetPos);

                if (distToTree > 1.5f)
                {
                    float3 dir = math.normalize(targetPos - transform.Position);
                    transform.Position += dir * citizen.MoveSpeed * DeltaTime;
                    transform.Rotation = quaternion.LookRotationSafe(dir, math.up());
                }
                else
                {
                    citizen.State = CitizenState.Gathering;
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

                if (distToDropoff > 2f)
                {
                    float3 dir = math.normalize(DropoffPosition - transform.Position);
                    transform.Position += dir * citizen.MoveSpeed * DeltaTime;
                    transform.Rotation = quaternion.LookRotationSafe(dir, math.up());
                }
                else
                {
                    Entity eventEntity = Ecb.CreateEntity(entity.Index);
                    Ecb.AddComponent(entity.Index, eventEntity, new ResourceGainedEvent { Amount = citizen.CurrentLoad });

                    citizen.CurrentLoad = 0;

                    if (citizen.TargetResource != Entity.Null) citizen.State = CitizenState.MovingToResource;
                    else citizen.State = CitizenState.Idle;
                }
                break;
        }
    }
}