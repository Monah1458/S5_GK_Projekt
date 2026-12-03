using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class UnitSelectionManager : MonoBehaviour
{

    [Header("UI References")]
    public RectTransform selectionBoxUI;

    private Vector2 mouseStartPos;
    private bool isDragging = false;
    private List<PlayerUnit> selectedUnits = new List<PlayerUnit>();
    public GameObject moveMarkerPrefab;
    private GameObject activeMarker;
    private void Update()
    {
        // 1. Handle Left Click (Selecting)
        if (Mouse.current.leftButton.wasPressedThisFrame && !BuildingManager.IsPlacingBuilding)
        {
            // NEW: If the mouse is over a UI button, don't start a selection!
            if (EventSystem.current.IsPointerOverGameObject()) return;

            mouseStartPos = Mouse.current.position.ReadValue();
            isDragging = true;

            if (selectionBoxUI != null) selectionBoxUI.gameObject.SetActive(true);
            DeselectAll();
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

        // 2. Handle Right Click (Moving)
        if (Mouse.current.rightButton.wasPressedThisFrame && selectedUnits.Count > 0 && !BuildingManager.IsPlacingBuilding)
        {
            if (EventSystem.current.IsPointerOverGameObject()) return; // Don't move if clicking UI
            MoveSelectedUnits();
        }
    }

    private void UpdateSelectionBoxUI()
    {
        if (selectionBoxUI == null) return;

        Vector2 currentMousePos = Mouse.current.position.ReadValue();

        // Find the bottom-left and top-right corners of the drag
        float minX = Mathf.Min(mouseStartPos.x, currentMousePos.x);
        float minY = Mathf.Min(mouseStartPos.y, currentMousePos.y);
        float maxX = Mathf.Max(mouseStartPos.x, currentMousePos.x);
        float maxY = Mathf.Max(mouseStartPos.y, currentMousePos.y);

        // Convert screen pixels to normalized Anchors (0 to 1)
        selectionBoxUI.anchorMin = new Vector2(minX / Screen.width, minY / Screen.height);
        selectionBoxUI.anchorMax = new Vector2(maxX / Screen.width, maxY / Screen.height);

        // Set offsets to 0 so it perfectly hugs the anchors
        selectionBoxUI.offsetMin = Vector2.zero;
        selectionBoxUI.offsetMax = Vector2.zero;
    }

    private void SelectUnitsInBox()
    {
        Vector2 currentMousePos = Mouse.current.position.ReadValue();

        float minX = Mathf.Min(mouseStartPos.x, currentMousePos.x);
        float minY = Mathf.Min(mouseStartPos.y, currentMousePos.y);
        float width = Mathf.Abs(currentMousePos.x - mouseStartPos.x);
        float height = Mathf.Abs(currentMousePos.y - mouseStartPos.y);

        Rect selectionRect = new Rect(minX, minY, width, height);

        PlayerUnit[] allUnits = FindObjectsOfType<PlayerUnit>();

        foreach (PlayerUnit unit in allUnits)
        {
            Vector3 screenPos = Camera.main.WorldToScreenPoint(unit.transform.position);

            // If the unit is on screen (z > 0) and inside the box
            if (screenPos.z > 0 && selectionRect.Contains(new Vector2(screenPos.x, screenPos.y)))
            {
                unit.SetSelected(true);
                selectedUnits.Add(unit);
            }
        }
    }

    private void DeselectAll()
    {
        foreach (PlayerUnit unit in selectedUnits)
        {
            unit.SetSelected(false);
        }
        selectedUnits.Clear();
    }

    private void MoveSelectedUnits()
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            foreach (PlayerUnit unit in selectedUnits)
            {
                unit.MoveTo(hit.point);
            }

            // Show the marker
            if (moveMarkerPrefab != null)
            {
                if (activeMarker != null) Destroy(activeMarker);
                activeMarker = Instantiate(moveMarkerPrefab, hit.point + new Vector3(0, 0.05f, 0), Quaternion.identity);
                Destroy(activeMarker, 0.5f); // Destroy after half a second
            }
        }
    }
}