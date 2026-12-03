using UnityEngine;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Random = UnityEngine.Random;

public class CitizenSpawnerBuilding : MonoBehaviour
{

    [Header("Spawner Settings")]
    public int maxCitizens = 3;
    public float spawnInterval = 5f;
    public float spawnRadius = 1.5f;

    private int currentCitizens = 0;
    private float timer = 0f;
    private bool isInitialized = false;

    private EntityManager entityManager;
    private Entity citizenPrefabEntity;

    public void Initialize()
    {
        if (isInitialized) return;
        isInitialized = true;

        entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;

        var prefabQuery = entityManager.CreateEntityQuery(typeof(CitizenPrefabTag), typeof(Prefab));
        var prefabs = prefabQuery.ToEntityArray(Unity.Collections.Allocator.Temp);

        if (prefabs.Length > 0)
        {
            citizenPrefabEntity = prefabs[0];
            timer = Random.Range(0f, spawnInterval * 0.5f);
            Debug.Log("✅ Spawner found Citizen Prefab!");
        }
        else
        {
            Debug.LogError("❌ Spawner could not find any Entity with CitizenPrefabTag in the SubScene!");
        }
        prefabs.Dispose();
    }

    private void Update()
    {
        if (!isInitialized || citizenPrefabEntity == Entity.Null) return;

        if (currentCitizens >= maxCitizens) return;
        if (!ResourceManager.Instance.HasAvailableHousing()) return;

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            SpawnCitizen();
        }
    }

    private void SpawnCitizen()
    {
        Entity newCitizen = entityManager.Instantiate(citizenPrefabEntity);

        Vector2 randomCircle = Random.insideUnitCircle.normalized * spawnRadius;
        float3 spawnPos = new float3(transform.position.x + randomCircle.x, 0f, transform.position.z + randomCircle.y);

        entityManager.SetComponentData(newCitizen, new LocalTransform
        {
            Position = spawnPos,
            Rotation = quaternion.identity,
            Scale = 1f
        });

        currentCitizens++;

        ResourceManager.Instance.AddPopulation(1);

        Debug.Log($"Spawned ECS Citizen! ({currentCitizens}/{maxCitizens})");
    }
}