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

    private BuildingData currentBuildingData; // ScriptableObject for UI data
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

            // Rotate building 90 degrees with 'R'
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

        // 1. Calculate Y-Offset so the building sits perfectly on the ground
        yOffset = 0f;
        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer rend in renderers) bounds.Encapsulate(rend.bounds);
            yOffset = -bounds.min.y;
        }

        // 2. Find the "entrance" child object dynamically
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

        // 3. Spawn the Grid Highlight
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

        // 4. Disable colliders and logic on the ghost
        Collider[] colliders = ghostObject.GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders) col.enabled = false;

        Woodcutter woodcutterScript = ghostObject.GetComponentInChildren<Woodcutter>();
        if (woodcutterScript != null) woodcutterScript.enabled = false;

        CitizenSpawnerBuilding citizenSpawner = ghostObject.GetComponentInChildren<CitizenSpawnerBuilding>();
        if (citizenSpawner != null) citizenSpawner.enabled = false;

        PlayerUnitSpawnerBuilding unitSpawner = ghostObject.GetComponentInChildren<PlayerUnitSpawnerBuilding>();
        if (unitSpawner != null) unitSpawner.enabled = false;

        Housing housingScript = ghostObject.GetComponentInChildren<Housing>();
        if (housingScript != null) housingScript.enabled = false;

        // 5. Make the ghost transparent/green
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

        // Use rotated size for perfect snapping
        int2 effectiveSize = GetRotatedSize(currentBuildingData.size, currentRotation);
        Vector3 snappedPos = GridManager.Instance.SnapToGrid(mousePos, new Vector2Int(effectiveSize.x, effectiveSize.y));

        snappedPos.y += yOffset;
        ghostObject.transform.position = snappedPos;

        // Make the grid follow the mouse
        if (activeGrid != null)
        {
            activeGrid.transform.position = new Vector3(snappedPos.x, 0.02f, snappedPos.z);
        }

        bool canPlace = CheckPlacementValidity(snappedPos);

        // Change Ghost Color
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
        // 1. ECS GRID CHECK (Checks for solid buildings using the ECS Grid)
        int2 effectiveSize = GetRotatedSize(currentBuildingData.size, currentRotation);

        if (!GridMath.CanPlace(entityManager, position, effectiveSize))
        {
            return false;
        }

        // 2. PHYSICS FOOTPRINT CHECK (Catches entrance triggers)
        Vector3 center = new Vector3(position.x, 0.5f, position.z);
        Vector3 halfExtents = new Vector3(effectiveSize.x / 2f - 0.05f, 0.5f, effectiveSize.y / 2f - 0.05f);

        Collider[] footprintColliders = Physics.OverlapBox(
            center, halfExtents, ghostObject.transform.rotation,
            buildingLayer, QueryTriggerInteraction.Collide
        );

        foreach (var col in footprintColliders)
        {
            if (col.gameObject == ghostObject || col.transform.IsChildOf(ghostObject.transform)) continue;

            // If our new building's body overlaps ANYTHING on the Building layer 
            // (whether it's a solid building or an invisible entrance trigger), we block it!
            return false;
        }

        // 3. ENTRANCE CHECK (Make sure OUR door isn't blocked by a solid wall)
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

                // If our door touches a solid building, block it.
                if (!col.isTrigger) return false;
            }
        }

        return true;
    }

    private void PlaceBuilding(Vector3 position)
    {
        ResourceManager.Instance.SpendResource(currentBuildingData.costType, currentBuildingData.costAmount);

        // 1. OCCUPY ECS GRID
        int2 effectiveSize = GetRotatedSize(currentBuildingData.size, currentRotation);
        GridMath.OccupyGrid(entityManager, position, effectiveSize, true);

        // Trigger Flow Field Update
        var gridQuery = entityManager.CreateEntityQuery(typeof(GridData));
        if (!gridQuery.IsEmpty)
        {
            Entity gridEntity = gridQuery.GetSingletonEntity();
            entityManager.AddComponent<NeedsFlowFieldUpdate>(gridEntity);
        }

        // 2. SPAWN VISUAL GAMEOBJECT
        position.y += yOffset;
        GameObject actualBuilding = Instantiate(currentBuildingData.prefab, position, ghostObject.transform.rotation);

        SetLayerRecursively(actualBuilding, LayerMask.NameToLayer("Building"));

        Renderer[] renderers = actualBuilding.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers) rend.material.color = Color.white;

        // 3. INITIALIZE GAMEOBJECT SCRIPTS
        Housing housing = actualBuilding.GetComponentInChildren<Housing>();
        if (housing != null) housing.Initialize();

        CitizenSpawnerBuilding citizenSpawner = actualBuilding.GetComponentInChildren<CitizenSpawnerBuilding>();
        if (citizenSpawner != null) citizenSpawner.Initialize();

        PlayerUnitSpawnerBuilding unitSpawner = actualBuilding.GetComponentInChildren<PlayerUnitSpawnerBuilding>();
        if (unitSpawner != null) unitSpawner.Initialize();

        // 4. SPAWN ECS ENTITY (For Flow Field / Pathfinding)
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

    // --- DEBUGGING GIZMOS ---
    private void OnDrawGizmos()
    {
        if (isPlacing && ghostObject != null && currentBuildingData != null)
        {
            Vector3 center = new Vector3(ghostObject.transform.position.x, 0.5f, ghostObject.transform.position.z);
            int2 effectiveSize = GetRotatedSize(currentBuildingData.size, currentRotation);

            Vector3 size = new Vector3(effectiveSize.x - 0.1f, 1f, effectiveSize.y - 0.1f);

            Matrix4x4 oldMatrix = Gizmos.matrix;

            // 1. Draw Footprint Box (Red)
            Gizmos.color = Color.red;
            Gizmos.matrix = Matrix4x4.TRS(center, ghostObject.transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, size);

            // 2. Draw Entrance Box (Blue)
            if (ghostEntrance != null)
            {
                Gizmos.color = Color.blue;
                Vector3 entPos = ghostEntrance.position;
                entPos.y = 0.5f;

                Gizmos.matrix = Matrix4x4.TRS(entPos, Quaternion.identity, Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, new Vector3(1f, 1f, 1f));
            }

            Gizmos.matrix = oldMatrix;
        }
    }
}