using UnityEngine;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

public class TownCenterDefense : MonoBehaviour
{
    public float attackRange = 4f;
    public float damagePerSecond = 50f; // Total damage taken per second if enemies are attacking

    private Health myHealth;
    private EntityManager entityManager;

    private void Start()
    {
        myHealth = GetComponent<Health>();
        entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
    }

    private void Update()
    {
        if (entityManager == null || myHealth == null) return;

        // 1. Query the ECS world for all enemies
        var query = entityManager.CreateEntityQuery(typeof(EnemyData), typeof(LocalTransform));
        var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
        var transforms = query.ToComponentDataArray<LocalTransform>(Unity.Collections.Allocator.Temp);

        int enemiesInRange = 0;

        // 2. Count how many are close to the Town Center
        for (int i = 0; i < entities.Length; i++)
        {
            float dist = math.distance(transforms[i].Position, transform.position);
            if (dist <= attackRange)
            {
                enemiesInRange++;
            }
        }

        // 3. Apply damage based on how many enemies are attacking
        if (enemiesInRange > 0)
        {
            // Damage scales with number of enemies
            float totalDamage = damagePerSecond * enemiesInRange * Time.deltaTime;
            myHealth.TakeDamage(totalDamage);

            // Optional: Log to see it working
            if (Time.frameCount % 60 == 0)
                Debug.Log($"Town Center is under attack by {enemiesInRange} enemies! Health: {myHealth.GetHealthPercentage() * 100}%");
        }

        entities.Dispose();
        transforms.Dispose();
    }
}