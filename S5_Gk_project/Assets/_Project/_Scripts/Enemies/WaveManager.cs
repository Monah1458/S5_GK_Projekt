using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using System.Collections;

public class WaveManager : MonoBehaviour
{
    [Header("Wave Settings")]
    public int currentWave = 0;
    public float preparationTime = 20f; // Time between waves
    public int baseEnemyCount = 50;
    public int enemiesAddedPerWave = 25;

    [Header("Spawning")]
    public float spawnRadius = 25f;
    public float timeBetweenSpawns = 0.05f; // Delay between spawning each enemy

    [Header("UI References (Optional)")]
    public TMPro.TextMeshProUGUI waveText;
    public TMPro.TextMeshProUGUI statusText;

    private EntityManager entityManager;
    private Entity enemyPrefabEntity;
    private EntityQuery enemyQuery;

    private bool isPreparing = false;
    private float prepTimer = 0f;
    private bool isSpawning = false;

    private void Start()
    {
        // Delay initialization by one frame to ensure ECS baking is complete
        StartCoroutine(InitializeWaveManager());
    }

    private System.Collections.IEnumerator InitializeWaveManager()
    {
        // Wait for the end of the frame to ensure ECS baking is 100% complete
        yield return new WaitForEndOfFrame();

        entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;

        enemyQuery = entityManager.CreateEntityQuery(typeof(EnemyTag));

        // Try to find the prefab
        var prefabQuery = entityManager.CreateEntityQuery(typeof(EnemyTag), typeof(Prefab));
        var prefabs = prefabQuery.ToEntityArray(Unity.Collections.Allocator.Temp);

        if (prefabs.Length > 0)
        {
            enemyPrefabEntity = prefabs[0];
            Debug.Log("✅ Found Enemy Prefab with 'Prefab' component.");
        }
        else
        {
            // Fallback: Just find ANY entity with the EnemyTag
            var fallbackQuery = entityManager.CreateEntityQuery(typeof(EnemyTag));
            var fallbackEntities = fallbackQuery.ToEntityArray(Unity.Collections.Allocator.Temp);

            if (fallbackEntities.Length > 0)
            {
                enemyPrefabEntity = fallbackEntities[0];
                Debug.Log("⚠️ Found Enemy Entity, but no 'Prefab' component. Using it anyway.");
            }
            else
            {
                Debug.LogError("❌ COULD NOT FIND ANY ENEMY ENTITIES AT ALL. Check your SubScene.");
            }
            fallbackEntities.Dispose();
        }

        prefabs.Dispose();

        if (enemyPrefabEntity != Entity.Null)
        {
            StartPreparationPhase();
        }
    }

    private void Update()
    {
        if (enemyPrefabEntity == Entity.Null) return;

        // 1. Handle Preparation Phase
        if (isPreparing)
        {
            prepTimer -= Time.deltaTime;
            if (statusText != null) statusText.text = $"Next Wave in: {Mathf.CeilToInt(prepTimer)}s";

            if (prepTimer <= 0f)
            {
                isPreparing = false;
                StartCoroutine(SpawnWave());
            }
        }

        // 2. Check if wave is cleared (Only if we aren't preparing and aren't currently spawning)
        if (!isPreparing && !isSpawning && currentWave > 0)
        {
            int enemiesRemaining = enemyQuery.CalculateEntityCount();

            if (statusText != null) statusText.text = $"Enemies Remaining: {enemiesRemaining}";

            if (enemiesRemaining == 0)
            {
                if (currentWave > 10)
                {
                    GameManager.TriggerVictory();
                    return;
                }
                currentWave++;
                StartPreparationPhase();
            }
        }
    }

    private void StartPreparationPhase()
    {
        isPreparing = true;
        prepTimer = preparationTime;

        if (waveText != null) waveText.text = $"Wave: {currentWave + 1}";
        Debug.Log($"Wave {currentWave} Cleared! Preparing for Wave {currentWave + 1}...");
    }

    private IEnumerator SpawnWave()
    {
        isSpawning = true;
        currentWave++;

        int enemyCount = baseEnemyCount + ((currentWave - 1) * enemiesAddedPerWave);
        Debug.Log($"🚨 WAVE {currentWave} STARTING! Spawning {enemyCount} enemies...");

        for (int i = 0; i < enemyCount; i++)
        {
            // Spawn Entity
            Entity newEnemy = entityManager.Instantiate(enemyPrefabEntity);

            // Random position on the edge of the map
            float angle = UnityEngine.Random.Range(0f, math.PI2);
            float distance = UnityEngine.Random.Range(spawnRadius * 0.9f, spawnRadius);
            float3 spawnPos = new float3(math.cos(angle) * distance, 0f, math.sin(angle) * distance);

            entityManager.SetComponentData(newEnemy, new LocalTransform
            {
                Position = spawnPos,
                Rotation = quaternion.identity,
                Scale = 1f
            });

            // Wait a small amount of time before spawning the next one to create a "pouring in" effect
            yield return new WaitForSeconds(timeBetweenSpawns);
        }

        isSpawning = false;
    }
}