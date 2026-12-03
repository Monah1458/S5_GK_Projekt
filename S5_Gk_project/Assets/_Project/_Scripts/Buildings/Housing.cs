using UnityEngine;

public class Housing : MonoBehaviour
{
    public int housingCapacity = 5;
    private bool isInitialized = false;

    // We now call this manually from the BuildingManager
    public void Initialize()
    {
        if (isInitialized) return;
        isInitialized = true;

        if (ResourceManager.Instance != null)
        {
            ResourceManager.Instance.AddMaxPopulation(housingCapacity);
        }
    }

    private void OnDestroy()
    {
        // Only remove population if we actually added it
        if (isInitialized && ResourceManager.Instance != null)
        {
            ResourceManager.Instance.RemoveMaxPopulation(housingCapacity);
        }
    }
}