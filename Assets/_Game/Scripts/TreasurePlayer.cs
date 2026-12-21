using UnityEngine;
using UnityEngine.InputSystem;

public sealed class TreasurePlayer : MonoBehaviour
{
    public TreasureGame game;
    public Vector2 Position => transform.position;
    public void BindGame(TreasureGame owner) { game = owner; }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || game == null) return;
        if (keyboard.rKey.wasPressedThisFrame) { game.Restart(); return; }
        if (!game.IsPlaying) return;
        float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        game.MovePlayer(new Vector2(x, y).normalized * (game.Settings.moveSpeed * Time.deltaTime));
        if (keyboard.spaceKey.wasPressedThisFrame) game.Dig();
    }
}
