using UnityEngine;

public sealed class TreasureHeldWeaponVisual : MonoBehaviour
{
    Transform weaponVisual;
    Vector2 lastDirection = Vector2.right;
    float recoilDistance, recoilDuration, recoilRemaining;
    public bool IsEquipped => weaponVisual != null;

    public void Equip(GameObject pickupPrefab)
    {
        if (pickupPrefab == null || weaponVisual != null) return;
        GameObject held = Instantiate(pickupPrefab, transform, false);
        held.name = "Held Pearl Harpoon";
        TreasurePickup pickup = held.GetComponent<TreasurePickup>();
        if (pickup != null) pickup.enabled = false;
        SpriteRenderer renderer = held.GetComponent<SpriteRenderer>();
        if (renderer != null) renderer.sortingOrder = 10;
        weaponVisual = held.transform;
        weaponVisual.localScale = Vector3.one * 0.055f;
        Aim(Vector2.right);
    }

public void Aim(Vector2 direction)
{
    if (weaponVisual == null || direction.sqrMagnitude < 0.0001f) return;
    direction.Normalize();
    lastDirection = direction;
    float side = direction.x < -0.01f ? -1f : direction.x > 0.01f ? 1f : Mathf.Sign(weaponVisual.localPosition.x);
    if (Mathf.Abs(side) < 0.5f) side = 1f;
    float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    float handOffset = 0.29f + Mathf.Abs(direction.x) * 0.11f;
    float recoil = recoilDuration > 0f ? recoilDistance * recoilRemaining / recoilDuration : 0f;
    Vector3 restingPosition = new Vector3(side * handOffset, 0.04f + direction.y * 0.16f, -0.34f);
    weaponVisual.localPosition = restingPosition - new Vector3(direction.x, direction.y, 0f) * recoil;
    weaponVisual.localRotation = Quaternion.Euler(0f, 0f, angle);
}


public void SetVisible(bool visible)
    {
        if (weaponVisual != null && weaponVisual.gameObject.activeSelf != visible)
            weaponVisual.gameObject.SetActive(visible);
    }


public void Kick(float distance, float seconds)
{
    if (weaponVisual == null || distance <= 0f || seconds <= 0f) return;
    recoilDistance = distance;
    recoilDuration = seconds;
    recoilRemaining = seconds;
    Aim(lastDirection);
}

void Update()
{
    if (recoilRemaining <= 0f) return;
    recoilRemaining = Mathf.Max(0f, recoilRemaining - Time.deltaTime);
    Aim(lastDirection);
}
}