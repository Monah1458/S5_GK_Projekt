using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public partial struct UnifiedCombatSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        float dt = SystemAPI.Time.DeltaTime;

        // --- PLAYERS ATTACKING ENEMIES ---
        var enemyQuery = SystemAPI.QueryBuilder().WithAll<EnemyFaction, LocalTransform>().Build();
        var enemyEntities = enemyQuery.ToEntityArray(Allocator.TempJob);
        var enemyTransforms = enemyQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);

        var healthLookup = SystemAPI.GetComponentLookup<HealthData>(false);

        state.Dependency = new PlayerCombatJob
        {
            DeltaTime = dt,
            Enemies = enemyEntities,
            EnemyTransforms = enemyTransforms,
            HealthLookup = healthLookup
        }.ScheduleParallel(state.Dependency);

        state.Dependency.Complete();
        enemyEntities.Dispose();
        enemyTransforms.Dispose();
    }
}

[BurstCompile]
public partial struct PlayerCombatJob : IJobEntity
{
    public float DeltaTime;
    [ReadOnly] public NativeArray<Entity> Enemies;
    [ReadOnly] public NativeArray<LocalTransform> EnemyTransforms;
    [NativeDisableParallelForRestriction] public ComponentLookup<HealthData> HealthLookup;

    void Execute(ref CombatStats combat, in LocalTransform transform, in PlayerFaction faction)
    {
        combat.CurrentCooldown -= DeltaTime;
        if (combat.CurrentCooldown > 0f) return;

        float closestDist = float.MaxValue;
        Entity target = Entity.Null;

        // Find closest enemy
        for (int i = 0; i < Enemies.Length; i++)
        {
            float dist = math.distance(transform.Position, EnemyTransforms[i].Position);
            if (dist < closestDist && dist <= combat.Range)
            {
                closestDist = dist;
                target = Enemies[i];
            }
        }

        if (target != Entity.Null && HealthLookup.HasComponent(target))
        {
            var health = HealthLookup[target];
            health.Current -= combat.Damage;
            HealthLookup[target] = health;

            combat.CurrentCooldown = combat.AttackCooldown;
            // Note: In a real game, you'd trigger a visual laser/arrow event here!
        }
    }
}