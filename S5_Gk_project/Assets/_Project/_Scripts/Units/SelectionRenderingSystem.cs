using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

public partial class SelectionRenderingSystem : SystemBase
{
    private GameObject selectionCirclePrefab;
    private Transform poolParent;

    protected override void OnCreate()
    {
        // Load the prefab from a Resources folder
        selectionCirclePrefab = Resources.Load<GameObject>("SelectionCirclePrefab");
        poolParent = new GameObject("SelectionCircles").transform;
    }

    protected override void OnUpdate()
    {
        if (selectionCirclePrefab == null) return;

        // Clean up old circles
        foreach (Transform child in poolParent)
        {
            // THE FIX IS HERE: Added UnityEngine.Object.
            UnityEngine.Object.Destroy(child.gameObject);
        }

        // Draw new ones
        foreach (var transform in SystemAPI.Query<RefRO<LocalTransform>>().WithAll<IsSelected>())
        {
            var circle = UnityEngine.Object.Instantiate(selectionCirclePrefab, transform.ValueRO.Position, Quaternion.identity, poolParent);
            circle.transform.position = new Vector3(transform.ValueRO.Position.x, 0.05f, transform.ValueRO.Position.z);
        }
    }
}