using Unity.Entities;
using Unity.Collections;

public partial struct UnifiedDeathSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        // Check ALL entities that have HealthData (Players and Enemies)
        foreach (var (health, entity) in SystemAPI.Query<RefRO<HealthData>>().WithEntityAccess())
        {
            if (health.ValueRO.Current <= 0f)
            {
                ecb.DestroyEntity(entity);
            }
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}