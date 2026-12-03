using UnityEngine;
using TMPro;

public class ResourceUI : MonoBehaviour
{
    public TextMeshProUGUI resourceText;

    private void Start()
    {
        if (ResourceManager.Instance == null) return;

        // Subscribe to BOTH events
        ResourceManager.Instance.OnResourcesChanged += UpdateUI;
        ResourceManager.Instance.OnPopulationChanged += UpdateUI;

        UpdateUI();
    }

    private void OnDestroy()
    {
        if (ResourceManager.Instance != null)
        {
            ResourceManager.Instance.OnResourcesChanged -= UpdateUI;
            ResourceManager.Instance.OnPopulationChanged -= UpdateUI;
        }
    }

    private void UpdateUI()
    {
        if (resourceText == null || ResourceManager.Instance == null) return;

        int wood = ResourceManager.Instance.GetResourceAmount(ResourceType.Wood);
        int stone = ResourceManager.Instance.GetResourceAmount(ResourceType.Stone);

        // NEW: Display Population
        int pop = ResourceManager.Instance.currentPopulation;
        int maxPop = ResourceManager.Instance.maxPopulation;

        // Format: Wood: 500 | Stone: 300 | Pop: 2/10
        resourceText.text = $"Wood: {wood} | Stone: {stone}\nPop: {pop}/{maxPop}";
    }
}