using Unity.Entities;
using UnityEngine;

public partial class ResourceManagerBridgeSystem : SystemBase
{
    protected override void OnUpdate()
    {
        var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);

        foreach (var (evt, entity) in SystemAPI.Query<RefRO<ResourceGainedEvent>>().WithEntityAccess())
        {
            if (ResourceManager.Instance != null)
            {
                ResourceManager.Instance.AddResource(ResourceType.Wood, evt.ValueRO.Amount);
            }

            ecb.DestroyEntity(entity);
        }

        ecb.Playback(EntityManager);
        ecb.Dispose();
    }
}