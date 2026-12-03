using UnityEngine;
using UnityEngine.UI;
using TMPro; // Assuming you are using TextMeshPro

public class BuildingUI : MonoBehaviour
{
    [Header("References")]
    public BuildingManager buildingManager;
    public Transform buttonContainer; // The BottomBar Panel
    public GameObject buttonPrefab;   // The UI Button Prefab we just made

    [Header("Data")]
    public BuildingData[] availableBuildings; // Drag your ScriptableObjects here

    private void Start()
    {
        GenerateButtons();
    }

    private void GenerateButtons()
    {
        // Safety check: Did you assign the container and prefab in the Inspector?
        if (buttonContainer == null || buttonPrefab == null)
        {
            Debug.LogError("UI Error: Button Container or Button Prefab is missing in the Inspector!");
            return;
        }

        // Clear existing buttons
        foreach (Transform child in buttonContainer)
        {
            Destroy(child.gameObject);
        }

        // Create a button for each building data asset
        foreach (BuildingData data in availableBuildings)
        {
            // Safety check: Is this array slot empty?
            if (data == null) continue;

            GameObject newButtonObj = Instantiate(buttonPrefab, buttonContainer);

            // Find the Image component. We will look on the button itself first.
            Image iconImage = newButtonObj.GetComponent<Image>();

            // If it's not on the button, try looking for a child named "Icon"
            if (iconImage == null)
            {
                Transform iconChild = newButtonObj.transform.Find("Icon");
                if (iconChild != null) iconImage = iconChild.GetComponent<Image>();
            }

            // If we found an image, set the sprite
            if (iconImage != null && data.icon != null)
            {
                iconImage.sprite = data.icon;
            }

            // Add the click listener
            Button button = newButtonObj.GetComponent<Button>();
            BuildingData currentData = data; // Local variable for closure
            button.onClick.AddListener(() => buildingManager.StartPlacingBuilding(currentData));
        }
    }
}