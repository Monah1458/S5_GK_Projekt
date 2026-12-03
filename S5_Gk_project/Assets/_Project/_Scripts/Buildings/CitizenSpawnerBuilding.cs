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
    private Transform entranceTransform;

    private EntityManager entityManager;
    private Entity citizenPrefabEntity;

    public void Initialize()
    {
        if (isInitialized) return;
        isInitialized = true;

        entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;


        Transform[] allChildren = GetComponentsInChildren<Transform>();
        foreach (Transform child in allChildren)
        {
            if (child.name.ToLower().Contains("entrance"))
            {
                entranceTransform = child;
                break;
            }
        }

        var prefabQuery = entityManager.CreateEntityQuery(typeof(CitizenPrefabTag), typeof(Prefab));
        var prefabs = prefabQuery.ToEntityArray(Unity.Collections.Allocator.Temp);

        if (prefabs.Length > 0)
        {
            citizenPrefabEntity = prefabs[0];
            timer = Random.Range(0f, spawnInterval * 0.5f);
        }
        else
        {
            var fallbackQuery = entityManager.CreateEntityQuery(typeof(CitizenPrefabTag));
            var fallbackEntities = fallbackQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
            if (fallbackEntities.Length > 0) citizenPrefabEntity = fallbackEntities[0];
            else Debug.LogError("❌ Spawner could not find Citizen Prefab.");
            fallbackEntities.Dispose();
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

        float3 spawnPos;
        quaternion spawnRot = quaternion.identity;

        if (entranceTransform != null)
        {
           
            spawnPos = entranceTransform.position;
            spawnRot = entranceTransform.rotation;
        }
        else
        {
            Vector2 randomCircle = Random.insideUnitCircle.normalized * (spawnRadius + 1f);
            spawnPos = new float3(transform.position.x + randomCircle.x, 0f, transform.position.z + randomCircle.y);

        }

        spawnPos.y = 0f;


        

        entityManager.SetComponentData(newCitizen, new LocalTransform
        {
            Position = spawnPos,
            Rotation = spawnRot,
        });

        currentCitizens++;
        ResourceManager.Instance.AddPopulation(1);
    }
}