using Unity.Entities;
using Unity.Collections;

public partial struct EnemyDeathSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        // Create a command buffer to record structural changes (destroying entities)
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        // Loop through all enemies
        foreach (var (enemy, entity) in SystemAPI.Query<RefRW<EnemyData>>().WithAll<EnemyTag>().WithEntityAccess())
        {
            if (enemy.ValueRO.Health <= 0)
            {
                ecb.DestroyEntity(entity);
            }
        }

        // Play back the recorded commands
        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}