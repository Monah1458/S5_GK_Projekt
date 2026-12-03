using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using System.Collections;

public class WaveManager : MonoBehaviour
{
    [Header("Wave Settings")]
    public int currentWave = 0;
    public float preparationTime = 20f;
    public int baseEnemyCount = 50;
    public int enemiesAddedPerWave = 25;

    [Header("Spawning")]
    public float spawnRadius = 25f;
    public float timeBetweenSpawns = 0.05f;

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
        StartCoroutine(InitializeWaveManager());
    }

    private IEnumerator InitializeWaveManager()
    {
        yield return new WaitForEndOfFrame();

        entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;

        enemyQuery = entityManager.CreateEntityQuery(typeof(EnemyFaction));

        // 1. Try to find the Enemy Prefab (with the Prefab component)
        var prefabQuery = entityManager.CreateEntityQuery(typeof(EnemyFaction), typeof(Prefab));
        var prefabs = prefabQuery.ToEntityArray(Unity.Collections.Allocator.Temp);

        if (prefabs.Length > 0)
        {
            enemyPrefabEntity = prefabs[0];
            Debug.Log("✅ WaveManager found Enemy Prefab (with Prefab component)!");
            StartPreparationPhase();
        }
        else
        {
            // 2. Fallback: Just look for the EnemyFaction tag
            var fallbackQuery = entityManager.CreateEntityQuery(typeof(EnemyFaction));
            var fallbackEntities = fallbackQuery.ToEntityArray(Unity.Collections.Allocator.Temp);

            if (fallbackEntities.Length > 0)
            {
                enemyPrefabEntity = fallbackEntities[0];
                Debug.Log("⚠️ WaveManager found Enemy Entity, but no 'Prefab' component. Using it anyway.");
                StartPreparationPhase();
            }
            else
            {
                Debug.LogError("❌ ECS Error: No Enemy Entity found at all! Check for compile errors or missing EnemyFaction tag.");
            }
            fallbackEntities.Dispose();
        }
        prefabs.Dispose();
    }

    private void Update()
    {
        if (enemyPrefabEntity == Entity.Null) return;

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

        if (!isPreparing && !isSpawning && currentWave > 0)
        {
            // Count how many enemies are left
            int enemiesRemaining = enemyQuery.CalculateEntityCount();

            if (statusText != null) statusText.text = $"Enemies Remaining: {enemiesRemaining}";

            if (enemiesRemaining == 0)
            {
                currentWave++;

                // Win condition
                if (currentWave > 10)
                {
                    GameManager.TriggerVictory();
                    return;
                }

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
            Entity newEnemy = entityManager.Instantiate(enemyPrefabEntity);

            float angle = UnityEngine.Random.Range(0f, math.PI2);
            float distance = UnityEngine.Random.Range(spawnRadius * 0.9f, spawnRadius);
            float3 spawnPos = new float3(math.cos(angle) * distance, 0f, math.sin(angle) * distance);

            entityManager.SetComponentData(newEnemy, new LocalTransform
            {
                Position = spawnPos,
                Rotation = quaternion.identity,
                Scale = 1f
            });

            yield return new WaitForSeconds(timeBetweenSpawns);
        }

        isSpawning = false;
    }
}