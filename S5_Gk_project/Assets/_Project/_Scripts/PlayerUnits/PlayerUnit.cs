using UnityEngine;
using UnityEngine.AI;

public class PlayerUnit : MonoBehaviour
{
    public GameObject selectionCirclePrefab;
    private GameObject activeCircle;
    private NavMeshAgent agent;
    public bool isSelected = false;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        // Spawn the selection circle underneath the unit
        if (selectionCirclePrefab != null)
        {
            activeCircle = Instantiate(selectionCirclePrefab, transform);
            activeCircle.transform.localPosition = new Vector3(0, -0.9f, 0); // Adjust Y based on capsule height
            activeCircle.SetActive(false); // Hide it by default
        }
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (activeCircle != null) activeCircle.SetActive(isSelected);
    }

    public void MoveTo(Vector3 destination)
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(destination);
        }
    }
}