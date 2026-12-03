using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class UnitSelectionManager : MonoBehaviour
{
    public RectTransform selectionBoxUI;
    public GameObject moveMarkerPrefab;

    private Vector2 mouseStartPos;
    private bool isDragging = false;

    private EntityManager entityManager;
    private EntityQuery playerQuery;

    private void Start()
    {
        entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        playerQuery = entityManager.CreateEntityQuery(typeof(PlayerFaction), typeof(LocalTransform));
    }

    private void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame && !BuildingManager.IsPlacingBuilding)
        {
            if (EventSystem.current.IsPointerOverGameObject()) return;

            mouseStartPos = Mouse.current.position.ReadValue();
            isDragging = true;
            if (selectionBoxUI != null) selectionBoxUI.gameObject.SetActive(true);

            // Deselect all
            entityManager.RemoveComponent<IsSelected>(playerQuery);
        }

        if (Mouse.current.leftButton.isPressed && isDragging)
        {
            UpdateSelectionBoxUI();
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame && isDragging)
        {
            isDragging = false;
            if (selectionBoxUI != null) selectionBoxUI.gameObject.SetActive(false);
            SelectUnitsInBox();
        }

        if (Mouse.current.rightButton.wasPressedThisFrame && !BuildingManager.IsPlacingBuilding)
        {
            if (EventSystem.current.IsPointerOverGameObject()) return;
            MoveSelectedUnits();
        }
    }

    private void SelectUnitsInBox()
    {
        Vector2 currentMousePos = Mouse.current.position.ReadValue();
        Rect selectionRect = new Rect(
            Mathf.Min(mouseStartPos.x, currentMousePos.x),
            Mathf.Min(mouseStartPos.y, currentMousePos.y),
            Mathf.Abs(currentMousePos.x - mouseStartPos.x),
            Mathf.Abs(currentMousePos.y - mouseStartPos.y)
        );

        var entities = playerQuery.ToEntityArray(Allocator.Temp);
        var transforms = playerQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);

        for (int i = 0; i < entities.Length; i++)
        {
            Vector3 screenPos = Camera.main.WorldToScreenPoint(transforms[i].Position);
            if (screenPos.z > 0 && selectionRect.Contains(new Vector2(screenPos.x, screenPos.y)))
            {
                // Add the ECS tag!
                entityManager.AddComponent<IsSelected>(entities[i]);
            }
        }
        entities.Dispose();
        transforms.Dispose();
    }

    private void MoveSelectedUnits()
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            var selectedQuery = entityManager.CreateEntityQuery(typeof(PlayerFaction), typeof(IsSelected));
            var entities = selectedQuery.ToEntityArray(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                Entity e = entities[i];

                // 1. Set the MoveOrder (Target destination)
                if (entityManager.HasComponent<MoveOrder>(e))
                    entityManager.SetComponentData(e, new MoveOrder { Destination = hit.point });
                else
                    entityManager.AddComponentData(e, new MoveOrder { Destination = hit.point });

                // 2. Clear the old path
                if (entityManager.HasBuffer<PathWaypoint>(e))
                    entityManager.GetBuffer<PathWaypoint>(e).Clear();

                // 3. Request a new path from current position to the clicked point
                float3 currentPos = entityManager.GetComponentData<LocalTransform>(e).Position;
                if (entityManager.HasComponent<PathRequest>(e))
                    entityManager.SetComponentData(e, new PathRequest { StartPos = currentPos, EndPos = hit.point });
                else
                    entityManager.AddComponentData(e, new PathRequest { StartPos = currentPos, EndPos = hit.point });
            }
            entities.Dispose();

            if (moveMarkerPrefab != null)
            {
                Instantiate(moveMarkerPrefab, hit.point + Vector3.up * 0.05f, Quaternion.identity);
            }
        }
    }

    private void UpdateSelectionBoxUI()
    {
        if (selectionBoxUI == null) return;
        Vector2 currentMousePos = Mouse.current.position.ReadValue();
        float minX = Mathf.Min(mouseStartPos.x, currentMousePos.x);
        float minY = Mathf.Min(mouseStartPos.y, currentMousePos.y);
        float maxX = Mathf.Max(mouseStartPos.x, currentMousePos.x);
        float maxY = Mathf.Max(mouseStartPos.y, currentMousePos.y);

        selectionBoxUI.anchorMin = new Vector2(minX / Screen.width, minY / Screen.height);
        selectionBoxUI.anchorMax = new Vector2(maxX / Screen.width, maxY / Screen.height);
        selectionBoxUI.offsetMin = Vector2.zero;
        selectionBoxUI.offsetMax = Vector2.zero;
    }
}