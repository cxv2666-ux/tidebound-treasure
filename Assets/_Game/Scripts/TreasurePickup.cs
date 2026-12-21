using UnityEngine;

public sealed class TreasurePickup : MonoBehaviour
{
    public TreasureRules.Loot Kind { get; private set; }
    float pickupRange;
    float baseY;

    public void Initialize(TreasureRules.Loot kind, float range, Color tint)
    {
        Kind = kind;
        pickupRange = range;
        baseY = transform.position.y;
        pickupRange = Mathf.Max(0.1f, pickupRange);
        var renderer = GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = tint;
            renderer.sortingOrder = 6;
        }
    }

    public float PickupRange => pickupRange;
    public void Bob(float offset) { transform.position = new Vector3(transform.position.x, baseY + offset, transform.position.z); }
}
