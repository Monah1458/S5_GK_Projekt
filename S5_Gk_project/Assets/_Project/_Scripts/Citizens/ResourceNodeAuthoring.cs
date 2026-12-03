using Unity.Entities;
using UnityEngine;

public class ResourceNodeAuthoring : MonoBehaviour
{
    public int amountAvailable = 50;
}

public class ResourceNodeBaker : Baker<ResourceNodeAuthoring>
{
    public override void Bake(ResourceNodeAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);
        AddComponent(entity, new ResourceNodeData { AmountAvailable = authoring.amountAvailable });
    }
}
