using UnityEngine;

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [SerializeField] private float cellSize = 1.0f; // Size of 1 grid square
    [SerializeField] private LayerMask groundLayer;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(this);
        else Instance = this;
    }

    // Converts a world position to a snapped grid position
    public Vector3 SnapToGrid(Vector3 worldPosition, Vector2Int buildingSize)
    {
        // If the size is odd, offset by 0.5. If even, offset by 0.
        float offsetX = (buildingSize.x % 2 == 0) ? 0f : 0.5f;
        float offsetZ = (buildingSize.y % 2 == 0) ? 0f : 0.5f;

        float x = Mathf.Round(worldPosition.x - offsetX) + offsetX;
        float z = Mathf.Round(worldPosition.z - offsetZ) + offsetZ;

        return new Vector3(x, 0, z);
    }
    // Gets the mouse position in the world using a raycast
    public Vector3 GetMouseWorldPosition()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hitInfo, 100f, groundLayer))
        {
            return hitInfo.point;
        }
        return Vector3.zero;
    }
}