using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TreasurePlayerV2 : MonoBehaviour
{
    TreasureGameV2 game;
        TreasureHeldWeaponVisual heldWeapon;
TreasureAttackAnimator swingAnimator;
    Transform shovelPivot;
public void BindGame(TreasureGameV2 owner)
{
    game = owner;
    swingAnimator = GetComponent<TreasureAttackAnimator>();
    shovelPivot = transform.Find("ShovelPivot");
    heldWeapon = GetComponent<TreasureHeldWeaponVisual>();
    if (heldWeapon == null) heldWeapon = gameObject.AddComponent<TreasureHeldWeaponVisual>();
    if (game.HasHarpoon) heldWeapon.Equip(game.Settings.harpoonPickupPrefab);
    RefreshWeaponMode();
}

void Update()
{
    if (game == null) return;
    var keyboard = Keyboard.current;
    if (keyboard != null && keyboard.rKey.wasPressedThisFrame) { game.Restart(); return; }
    if (!game.IsPlaying || game.IsChoosingUpgrade) return;
    if (game.HasHarpoon && heldWeapon != null && !heldWeapon.IsEquipped)
        heldWeapon.Equip(game.Settings.harpoonPickupPrefab);
    RefreshWeaponMode();

    Vector2 moveDirection = Vector2.zero;
    if (keyboard != null)
    {
        float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        moveDirection = new Vector2(x, y).normalized;
        if (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame)
            game.Dodge(moveDirection);
    }
    game.MovePlayer(moveDirection * (game.Settings.moveSpeed * Time.deltaTime));

    var mouse = Mouse.current;
    if (mouse == null) { game.ClearHarpoonTarget(); return; }
    Vector2 pointer = mouse.position.ReadValue();
    Camera aimCamera = Camera.main;
    if (aimCamera == null) { game.ClearHarpoonTarget(); return; }
    float depth = Mathf.Abs(transform.position.z - aimCamera.transform.position.z);
    Vector3 aimPoint = aimCamera.ScreenToWorldPoint(new Vector3(pointer.x, pointer.y, depth));
    Vector2 aimDirection = (Vector2)aimPoint - (Vector2)transform.position;
    if (HasRangedWeaponReady())
    {
        TreasureCreature target = game.FindHarpoonTarget(transform.position);
        if (target != null) aimDirection = (Vector2)target.transform.position - (Vector2)transform.position;
    }
    else game.ClearHarpoonTarget();
    if (aimDirection.sqrMagnitude > 0.0001f)
    {
        game.SetFacing(aimDirection);
        if (game.HasHarpoon && heldWeapon != null) heldWeapon.Aim(aimDirection);
    }

    if (mouse.rightButton.wasPressedThisFrame) game.Dig();
    if (!mouse.leftButton.wasPressedThisFrame) return;
    if (HasRangedWeaponReady())
    {
        if (game.FireHarpoon(aimDirection))
        {
            heldWeapon.Kick(game.Settings.harpoonRecoilDistance, game.Settings.harpoonRecoilDuration);
            RefreshWeaponMode();
        }
        return;
    }
    if (game.Attack() && swingAnimator != null)
        swingAnimator.Play(game.Settings.swingDuration, game.Settings.swingArcDegrees, game.FacingAngle);
}


bool HasRangedWeaponReady()
{
    return game != null && game.HasHarpoon && game.HarpoonAmmo > 0 && heldWeapon != null && heldWeapon.IsEquipped;
}

void RefreshWeaponMode()
{
    bool rangedReady = HasRangedWeaponReady();
    if (shovelPivot != null && shovelPivot.gameObject.activeSelf != !rangedReady)
        shovelPivot.gameObject.SetActive(!rangedReady);
    if (heldWeapon != null) heldWeapon.SetVisible(rangedReady);
}
}
