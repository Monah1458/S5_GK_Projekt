using System;
using System.Collections.Generic;
using UnityEngine;

public enum ResourceType { Wood, Stone, Food, Gold }

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    private Dictionary<ResourceType, int> resources = new Dictionary<ResourceType, int>();
    public event Action OnResourcesChanged;

    [Header("Population")]
    public int currentPopulation = 0;
    public int maxPopulation = 10; // Base pop from Town Center
    public event Action OnPopulationChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) Destroy(this);
        else Instance = this;

        resources[ResourceType.Wood] = 500;
        resources[ResourceType.Stone] = 300;
        resources[ResourceType.Food] = 200;
        resources[ResourceType.Gold] = 100;
    }

    // --- Existing Resource Methods ---
    public int GetResourceAmount(ResourceType type) => resources[type];
    public bool CanAfford(ResourceType type, int amount) => resources[type] >= amount;
    public void SpendResource(ResourceType type, int amount) { if (CanAfford(type, amount)) { resources[type] -= amount; OnResourcesChanged?.Invoke(); } }
    public void AddResource(ResourceType type, int amount) { resources[type] += amount; OnResourcesChanged?.Invoke(); }

    // --- NEW Population Methods ---
    public bool HasAvailableHousing()
    {
        return currentPopulation < maxPopulation;
    }

    public void AddPopulation(int amount)
    {
        currentPopulation += amount;
        OnPopulationChanged?.Invoke();
    }

    public void RemovePopulation(int amount)
    {
        currentPopulation = Mathf.Max(0, currentPopulation - amount);
        OnPopulationChanged?.Invoke();
    }

    public void AddMaxPopulation(int amount)
    {
        maxPopulation += amount;
        OnPopulationChanged?.Invoke();
    }

    public void RemoveMaxPopulation(int amount)
    {
        maxPopulation = Mathf.Max(0, maxPopulation - amount);
        OnPopulationChanged?.Invoke();
    }
}