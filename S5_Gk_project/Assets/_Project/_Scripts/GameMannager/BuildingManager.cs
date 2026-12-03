using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public class BuildingManager : MonoBehaviour
{
    public static bool IsPlacingBuilding = false;

    [Header("Placement Settings")]
    public LayerMask buildingLayer;
    public GameObject gridHighlightPrefab;

    private BuildingData currentBuildingData;
    private GameObject ghostObject;
    private GameObject activeGrid;
    private Transform ghostEntrance;

    private bool isPlacing = false;
    private float currentRotation = 0f;
    private float yOffset = 0f;

    private EntityManager entityManager;

    private void Start()
    {
        entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
    }

    private void Update()
    {
        if (isPlacing)
        {
            UpdatePlacement();

            if (Keyboard.current.rKey.wasPressedThisFrame)
            {
                currentRotation += 90f;
                if (currentRotation >= 360f) currentRotation = 0f;
                ghostObject.transform.rotation = Quaternion.Euler(0, currentRotation, 0);
            }
        }
    }

    public void StartPlacingBuilding(BuildingData data)
    {
        if (isPlacing) CancelPlacement();
        if (!ResourceManager.Instance.CanAfford(data.costType, data.costAmount)) return;

        currentBuildingData = data;
        IsPlacingBuilding = true;

        ghostObject = Instantiate(data.prefab);
        ghostObject.transform.rotation = Quaternion.Euler(0, currentRotation, 0);

        yOffset = 0f;
        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer rend in renderers) bounds.Encapsulate(rend.bounds);
            yOffset = -bounds.min.y;
        }

        ghostEntrance = null;
        Transform[] allChildren = ghostObject.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in allChildren)
        {
            if (child.name.ToLower().Contains("entrance"))
            {
                ghostEntrance = child;
                break;
            }
        }

        if (gridHighlightPrefab != null)
        {
            activeGrid = Instantiate(gridHighlightPrefab);
            activeGrid.transform.localRotation = Quaternion.Euler(90, 0, 0);

            float gridSize = Mathf.Max(data.size.x, data.size.y) + 2;
            activeGrid.transform.localScale = new Vector3(gridSize, gridSize, 1);

            Renderer gridRend = activeGrid.GetComponent<Renderer>();
            gridRend.material.mainTextureScale = new Vector2(gridSize, gridSize);
            gridRend.material.mainTextureOffset = new Vector2(0.5f, 0.5f);
        }

        Collider[] colliders = ghostObject.GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders) col.enabled = false;

        Woodcutter woodcutterScript = ghostObject.GetComponentInChildren<Woodcutter>();
        if (woodcutterScript != null) woodcutterScript.enabled = false;

        CitizenSpawnerBuilding spawnerScript = ghostObject.GetComponentInChildren<CitizenSpawnerBuilding>();
        if (spawnerScript != null) spawnerScript.enabled = false;

        Housing housingScript = ghostObject.GetComponentInChildren<Housing>();
        if (housingScript != null) housingScript.enabled = false;

        foreach (Renderer rend in renderers)
        {
            if (activeGrid != null && rend.gameObject == activeGrid) continue;
            rend.material.color = new Color(0, 1, 0, 0.5f);
        }

        isPlacing = true;
    }

    // Helper function to swap X and Y if rotated 90 or 270 degrees
    private int2 GetRotatedSize(Vector2Int baseSize, float rotation)
    {
        int rot = Mathf.RoundToInt(rotation);
        rot = (rot % 360 + 360) % 360; // Normalize to 0, 90, 180, 270

        if (rot == 90 || rot == 270)
        {
            return new int2(baseSize.y, baseSize.x); // Swapped
        }
        return new int2(baseSize.x, baseSize.y);
    }

    private void UpdatePlacement()
    {
        Vector3 mousePos = GridManager.Instance.GetMouseWorldPosition();

        // USE ROTATED SIZE FOR SNAPPING
        int2 effectiveSize = GetRotatedSize(currentBuildingData.size, currentRotation);
        Vector3 snappedPos = GridManager.Instance.SnapToGrid(mousePos, new Vector2Int(effectiveSize.x, effectiveSize.y));

        snappedPos.y += yOffset;
        ghostObject.transform.position = snappedPos;

        if (activeGrid != null)
        {
            activeGrid.transform.position = new Vector3(snappedPos.x, 0.02f, snappedPos.z);
        }

        bool canPlace = CheckPlacementValidity(snappedPos);

        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>();
        Color ghostColor = canPlace ? new Color(0, 1, 0, 0.5f) : new Color(1, 0, 0, 0.5f);

        foreach (Renderer rend in renderers)
        {
            if (activeGrid != null && rend.gameObject == activeGrid) continue;
            rend.material.color = ghostColor;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame && canPlace)
        {
            PlaceBuilding(snappedPos);
        }
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            CancelPlacement();
        }
    }

    private bool CheckPlacementValidity(Vector3 position)
    {
        // USE ROTATED SIZE FOR GRID CHECK
        int2 effectiveSize = GetRotatedSize(currentBuildingData.size, currentRotation);

        if (!GridMath.CanPlace(entityManager, position, effectiveSize))
        {
            return false;
        }

        if (ghostEntrance != null)
        {
            Vector3 entranceCheckPos = ghostEntrance.position;
            entranceCheckPos.y = 0.5f;
            Vector3 entranceExtents = new Vector3(0.45f, 0.5f, 0.45f);

            Collider[] entranceColliders = Physics.OverlapBox(
                entranceCheckPos, entranceExtents, ghostObject.transform.rotation,
                buildingLayer, QueryTriggerInteraction.Collide
            );

            foreach (var col in entranceColliders)
            {
                if (col.gameObject == ghostObject || col.transform.IsChildOf(ghostObject.transform)) continue;
                if (!col.isTrigger) return false;
            }
        }

        return true;
    }

    private void PlaceBuilding(Vector3 position)
    {
        ResourceManager.Instance.SpendResource(currentBuildingData.costType, currentBuildingData.costAmount);

        // USE ROTATED SIZE FOR OCCUPYING GRID
        int2 effectiveSize = GetRotatedSize(currentBuildingData.size, currentRotation);
        GridMath.OccupyGrid(entityManager, position, effectiveSize, true);

        var gridQuery = entityManager.CreateEntityQuery(typeof(GridData));
        if (!gridQuery.IsEmpty)
        {
            Entity gridEntity = gridQuery.GetSingletonEntity();
            entityManager.AddComponent<NeedsFlowFieldUpdate>(gridEntity);
        }

        position.y += yOffset;
        GameObject actualBuilding = Instantiate(currentBuildingData.prefab, position, ghostObject.transform.rotation);

        SetLayerRecursively(actualBuilding, LayerMask.NameToLayer("Building"));

        Renderer[] renderers = actualBuilding.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers) rend.material.color = Color.white;

        Housing housing = actualBuilding.GetComponentInChildren<Housing>();
        if (housing != null) housing.Initialize();

        CitizenSpawnerBuilding spawner = actualBuilding.GetComponentInChildren<CitizenSpawnerBuilding>();
        if (spawner != null) spawner.Initialize();

        var prefabQuery = entityManager.CreateEntityQuery(typeof(BuildingGridData), typeof(Prefab));
        var prefabEntities = prefabQuery.ToEntityArray(Unity.Collections.Allocator.Temp);

        if (prefabEntities.Length > 0)
        {
            Entity buildingEntity = entityManager.Instantiate(prefabEntities[0]);

            entityManager.SetComponentData(buildingEntity, new LocalTransform
            {
                Position = position,
                Rotation = Quaternion.Euler(0, currentRotation, 0),
                Scale = 1f
            });

            var bData = entityManager.GetComponentData<BuildingGridData>(buildingEntity);
            var grid = gridQuery.GetSingleton<GridData>();

            // Set the ECS data to the effective (rotated) size
            bData.GridOrigin = GridMath.WorldToGrid(position, effectiveSize, grid);
            bData.Size = effectiveSize;
            entityManager.SetComponentData(buildingEntity, bData);
        }
        prefabEntities.Dispose();

        CancelPlacement();
    }

    private void CancelPlacement()
    {
        Destroy(ghostObject);
        if (activeGrid != null) Destroy(activeGrid);
        isPlacing = false;
        IsPlacingBuilding = false;
        currentBuildingData = null;
        ghostEntrance = null;
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        if (obj == null) return;
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}