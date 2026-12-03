using UnityEngine;
using UnityEngine.AI;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

public class Soldier : MonoBehaviour
{
    [Header("Combat Settings")]
    public float attackRange = 8f;
    public float damage = 25f;
    public float attackCooldown = 1f;
    public float chaseDistance = 20f; // How far they will run to chase an enemy

    private NavMeshAgent agent;
    private float attackTimer = 0f;
    private float scanTimer = 0f;

    private Entity targetEnemy;
    private EntityManager entityManager;
    private EntityQuery enemyQuery;
    private LineRenderer lineRenderer;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;

        // Cache the query for performance (don't create it every frame)
       // enemyQuery = entityManager.CreateEntityQuery(typeof(EnemyData), typeof(LocalTransform));

        // Setup a simple laser line for shooting
        lineRenderer = gameObject.AddComponent<LineRenderer>();
        lineRenderer.startWidth = 0.1f;
        lineRenderer.endWidth = 0.1f;
        lineRenderer.material = new Material(Shader.Find("Unlit/Color"));
        lineRenderer.material.color = Color.yellow;
        lineRenderer.enabled = false;
    }

    private void Update()
    {
        attackTimer -= Time.deltaTime;
        scanTimer -= Time.deltaTime;

        // 1. If we don't have a target, scan for one every 0.2 seconds
        if (targetEnemy == Entity.Null && scanTimer <= 0f)
        {
            scanTimer = 0.2f;
            FindClosestEnemy();
        }

        // 2. Handle combat with the target
        if (targetEnemy != Entity.Null)
        {
            // Check if the enemy is still alive
            if (!entityManager.Exists(targetEnemy))
            {
                targetEnemy = Entity.Null;
                return;
            }

            float3 enemyPos = entityManager.GetComponentData<LocalTransform>(targetEnemy).Position;
            float distance = Vector3.Distance(transform.position, enemyPos);

            if (distance <= attackRange)
            {
                // In range: Stop moving, face the enemy, and shoot
                if (agent.hasPath) agent.ResetPath();

                Vector3 lookPos = new Vector3(enemyPos.x, transform.position.y, enemyPos.z);
                transform.LookAt(lookPos);

                if (attackTimer <= 0f)
                {
                    attackTimer = attackCooldown;
                    ShootEnemy(new Vector3(enemyPos.x, enemyPos.y, enemyPos.z));
                }
            }
            else if (distance <= chaseDistance)
            {
                // Out of range but within chase distance: Move towards the enemy
                agent.SetDestination(new Vector3(enemyPos.x, 0, enemyPos.z));
            }
            else
            {
                // Enemy ran too far away, forget about them
                targetEnemy = Entity.Null;
            }
        }
    }

    private void FindClosestEnemy()
    {
        // Get all current enemies from the ECS world
        var entities = enemyQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
        var transforms = enemyQuery.ToComponentDataArray<LocalTransform>(Unity.Collections.Allocator.Temp);

        float closestDistance = Mathf.Infinity;
        Entity closestEntity = Entity.Null;

        for (int i = 0; i < entities.Length; i++)
        {
            float dist = Vector3.Distance(transform.position, transforms[i].Position);

            if (dist < closestDistance && dist <= chaseDistance)
            {
                closestDistance = dist;
                closestEntity = entities[i];
            }
        }

        targetEnemy = closestEntity;

        // Always dispose of temporary arrays to prevent memory leaks!
        entities.Dispose();
        transforms.Dispose();
    }

    private void ShootEnemy(Vector3 enemyPos)
    {
        // Deal damage
        //EnemyData data = entityManager.GetComponentData<EnemyData>(targetEnemy);
        //data.Health -= damage;
        //entityManager.SetComponentData(targetEnemy, data);

        //// Show laser
        //StartCoroutine(ShowLaser(enemyPos));
    }

    private System.Collections.IEnumerator ShowLaser(Vector3 targetPos)
    {
        lineRenderer.SetPosition(0, transform.position + Vector3.up * 0.5f);
        lineRenderer.SetPosition(1, targetPos + Vector3.up * 0.5f);
        lineRenderer.enabled = true;

        yield return new WaitForSeconds(0.05f);

        lineRenderer.enabled = false;
    }
}