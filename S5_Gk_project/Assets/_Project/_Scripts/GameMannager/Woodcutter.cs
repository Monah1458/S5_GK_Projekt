using UnityEngine;

public class Woodcutter : MonoBehaviour
{
    [SerializeField] private float productionInterval = 2f; // Every 2 seconds
    [SerializeField] private int amountProduced = 10;

    private float timer;

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= productionInterval)
        {
            timer = 0f;
            ResourceManager.Instance.AddResource(ResourceType.Wood, amountProduced);
            Debug.Log($"Produced 10 Wood! Total: {ResourceManager.Instance.GetResourceAmount(ResourceType.Wood)}");
        }
    }
}