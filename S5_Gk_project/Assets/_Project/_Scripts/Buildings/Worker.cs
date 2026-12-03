using UnityEngine;
using UnityEngine.AI;

public class Worker : MonoBehaviour
{
    public enum State { Idle, MovingToResource, Gathering, ReturningToDropoff }
    public State currentState = State.Idle;

    [Header("Worker Stats")]
    public int carryCapacity = 10;

    private int currentLoad = 0;
    private ResourceNode targetNode;
    private Transform dropoffPoint;
    private NavMeshAgent agent;

    private float gatherTimer = 0f;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        GameObject tc = GameObject.FindGameObjectWithTag("TownCenter");
        if (tc != null) dropoffPoint = tc.transform;
    }

    private void Update()
    {
        switch (currentState)
        {
            case State.Idle:
                if (targetNode == null) FindNearestTree();
                break;

            case State.MovingToResource:
                if (targetNode == null) { currentState = State.Idle; return; }

                // MANUAL DISTANCE CHECK: If close enough, start gathering
                float distanceToTree = Vector3.Distance(transform.position, targetNode.transform.position);

                if ((!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance) || distanceToTree <= 2.5f)
                {
                    currentState = State.Gathering;
                    agent.isStopped = true;
                    // Rotate to face the tree
                    transform.LookAt(targetNode.transform.position);
                }
                break;

            case State.Gathering:
                if (targetNode == null) { currentState = State.Idle; return; }

                gatherTimer += Time.deltaTime;
                if (gatherTimer >= 1f)
                {
                    gatherTimer = 0f;

                    bool gotResource = targetNode.ExtractResource(1);

                    if (gotResource)
                    {
                        currentLoad++;
                        if (currentLoad >= carryCapacity)
                        {
                            StartReturning();
                        }
                    }
                    else
                    {
                        targetNode = null;
                        if (currentLoad > 0) StartReturning();
                        else currentState = State.Idle;
                    }
                }
                break;

            case State.ReturningToDropoff:
                if (dropoffPoint == null) return;

                if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
                {
                    ResourceManager.Instance.AddResource(ResourceType.Wood, currentLoad);
                    currentLoad = 0;

                    if (targetNode != null) StartMovingToResource(targetNode);
                    else currentState = State.Idle;
                }
                break;
        }
    }

    private void FindNearestTree()
    {
        GameObject[] trees = GameObject.FindGameObjectsWithTag("Tree");
        float closestDistance = Mathf.Infinity;
        ResourceNode nearestNode = null;

        foreach (GameObject tree in trees)
        {
            ResourceNode node = tree.GetComponent<ResourceNode>();
            // Only look for trees that still have wood!
            if (node != null && node.amountAvailable > 0)
            {
                float distance = Vector3.Distance(transform.position, tree.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    nearestNode = node;
                }
            }
        }

        if (nearestNode != null)
        {
            targetNode = nearestNode;
            StartMovingToResource(targetNode);
        }
    }

    private void StartMovingToResource(ResourceNode node)
    {
        targetNode = node;
        currentState = State.MovingToResource;
        agent.isStopped = false;

        // If the tree has a large collider, we need to stop a bit further away
        agent.stoppingDistance = 1.5f;
        agent.SetDestination(targetNode.transform.position);
    }

    private void StartReturning()
    {
        currentState = State.ReturningToDropoff;
        agent.isStopped = false;
        agent.SetDestination(dropoffPoint.position);
    }
}