using UnityEngine;

[CreateAssetMenu(fileName = "New Building", menuName = "Ironhold/Building Data")]
public class BuildingData : ScriptableObject
{
    public string buildingName;
    [TextArea] public string description; // For the tooltip
    public Sprite icon;                   //  For the UI button
    public GameObject prefab;
    public ResourceType costType;
    public int costAmount;
    public Vector2Int size; //grid
}