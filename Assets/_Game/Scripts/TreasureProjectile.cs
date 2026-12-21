using UnityEngine;

public sealed class TreasureProjectile : MonoBehaviour
{
    TreasureGameV2 game;
    TreasureCreature lockedTarget;

    Vector2 direction;
    float remainingDistance;
    bool initialized;

public void Initialize(TreasureGameV2 owner, Vector2 shotDirection, TreasureCreature target = null)
    {
        game = owner;
        lockedTarget = target;
        direction = shotDirection.sqrMagnitude > 0.0001f ? shotDirection.normalized : Vector2.right;
        remainingDistance = game.Settings.harpoonRange;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        initialized = true;
    }

void Update()
    {
        if (!initialized) return;
        if (game == null || !game.IsPlaying)
        {
            Destroy(gameObject);
            return;
        }

        float deltaTime = Time.deltaTime;
        if (lockedTarget != null && lockedTarget.Health > 0 && !lockedTarget.IsConcealed)
        {
            Vector2 toTarget = (Vector2)lockedTarget.transform.position - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.0001f)
                direction = TreasureRules.SteerDirection(direction, toTarget, game.Settings.harpoonGuidanceTurnSpeed * deltaTime);
        }

        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        float step = Mathf.Min(game.Settings.harpoonProjectileSpeed * deltaTime, remainingDistance);
        Vector2 next = (Vector2)transform.position + direction * step;
        if (!game.ProjectilePathOpen(next) || game.TryHitCreature(next, game.Settings.harpoonHitRadius, game.HarpoonDamage))
        {
            Destroy(gameObject);
            return;
        }

        transform.position = new Vector3(next.x, next.y, transform.position.z);
        remainingDistance -= step;
        if (remainingDistance <= 0.0001f) Destroy(gameObject);
    }
}