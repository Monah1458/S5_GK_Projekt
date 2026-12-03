using UnityEngine;

public class ResourceNode : MonoBehaviour
{
    public ResourceType resourceType;
    public int amountAvailable = 30;

    private bool isDepleted = false;

    public bool ExtractResource(int amount)
    {
        if (isDepleted) return false;

        amountAvailable -= amount;
        

        if (amountAvailable <= 0)
        {
            amountAvailable = 0;
            isDepleted = true;

            // Destroy the whole tree, even if this script is on a child object
            if (transform.parent != null) Destroy(transform.parent.gameObject);
            else Destroy(gameObject);

            return false;
        }
        return true;
    }
}