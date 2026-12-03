using UnityEngine;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Random = UnityEngine.Random;

public class PlayerUnitSpawnerBuilding : MonoBehaviour
{
    [Header("Spawner Settings")]
    public int maxSoldiers = 10;
    public float spawnInterval = 5f;
    public float spawnRadius = 1.5f;

    private int currentSoldiers = 0;
    private float timer = 0f;
    private bool isInitialized = false;
    private Transform entranceTransform;

    private EntityManager entityManager;
    private Entity playerUnitPrefabEntity;

    public void Initialize()
    {
        if (isInitialized) return;
        isInitialized = true;

        entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;

        // 1. Find the entrance child object
        Transform[] allChildren = GetComponentsInChildren<Transform>();
        foreach (Transform child in allChildren)
        {
            if (child.name.ToLower().Contains("entrance"))
            {
                entranceTransform = child;
                break;
            }
        }

        // 2. Find the Player Prefab
        var prefabQuery = entityManager.CreateEntityQuery(typeof(PlayerFaction), typeof(Prefab));
        var prefabs = prefabQuery.ToEntityArray(Unity.Collections.Allocator.Temp);

        if (prefabs.Length > 0)
        {
            playerUnitPrefabEntity = prefabs[0];
            timer = Random.Range(0f, spawnInterval * 0.5f);
        }
        else
        {
            var fallbackQuery = entityManager.CreateEntityQuery(typeof(PlayerFaction));
            var fallbackEntities = fallbackQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
            if (fallbackEntities.Length > 0) playerUnitPrefabEntity = fallbackEntities[0];
            else Debug.LogError("❌ Barracks could not find Player Unit Prefab.");
            fallbackEntities.Dispose();
        }
        prefabs.Dispose();
    }

    private void Update()
    {
        if (!isInitialized || playerUnitPrefabEntity == Entity.Null) return;
        if (currentSoldiers >= maxSoldiers) return;

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            SpawnSoldier();
        }
    }

    private void SpawnSoldier()
    {
        Entity newSoldier = entityManager.Instantiate(playerUnitPrefabEntity);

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


        entityManager.SetComponentData(newSoldier, new LocalTransform
        {
            Position = spawnPos,
            Rotation = spawnRot,
            Scale = 1f
        });
        spawnPos.y = 1f;

        
        currentSoldiers++;
    }
}