using UnityEngine;

public sealed class TreasureCreature : MonoBehaviour
{
    TreasureGameV2 game;
    Transform target;
    SpriteRenderer sprite;
        float windupDuration, lungeSpeed, attackRange, attackCooldownDuration;
    float attackCooldownRemaining, windupRemaining, lungeRemaining;
    Vector3 baseScale;
        SpriteRenderer concealmentCover;
    bool isBoss, concealed, nextBossAttackIsSlam, isBossSlamWindup;
    int attackDamage = 1;
    public bool IsBoss => isBoss;
    public int Health => health;
    public bool IsConcealed => concealed;
    public bool IsChargingSlam => isBoss && isBossSlamWindup && windupRemaining > 0f;

Vector2 lungeDirection;
float speed, aggroDistance, contactRange, flashTimer;
    int health;
    Color baseColor;

public void Initialize(TreasureGameV2 owner, Transform player, float moveSpeed, float aggro, float touchRange, int hitPoints, bool boss = false, SpriteRenderer cover = null)
{
    game = owner;
    target = player;
    isBoss = boss;
    concealmentCover = cover;
    concealed = cover != null;
    speed = moveSpeed;
    aggroDistance = aggro;
    contactRange = touchRange;
    health = hitPoints;
    sprite = GetComponent<SpriteRenderer>();
    if (sprite != null)
    {
        baseColor = sprite.color;
        sprite.enabled = !concealed;
    }
    baseScale = transform.localScale;
    attackDamage = isBoss ? game.Settings.bossDamage : 1;
    windupDuration = isBoss ? game.Settings.bossWindup : game.Settings.creatureWindup;
    lungeSpeed = isBoss ? game.Settings.bossLungeSpeed : game.Settings.creatureLungeSpeed;
    attackRange = isBoss ? game.Settings.bossAttackRange : game.Settings.creatureAttackRange;
    attackCooldownDuration = isBoss ? game.Settings.bossAttackCooldown : game.Settings.creatureAttackCooldown;
    nextBossAttackIsSlam = false;
    isBossSlamWindup = false;
    attackCooldownRemaining = windupRemaining = lungeRemaining = 0f;
    if (isBoss)
    {
        speed = game.Settings.bossMoveSpeed;
        health = game.Settings.bossHealth;
    }
}

void Update()
{
    if (game == null || target == null || !game.IsPlaying || game.IsChoosingUpgrade) return;
    float deltaTime = Time.deltaTime;
    attackCooldownRemaining = Mathf.Max(0f, attackCooldownRemaining - deltaTime);
    flashTimer = Mathf.Max(0f, flashTimer - deltaTime);
    Vector2 delta = (Vector2)target.position - (Vector2)transform.position;
    float distance = delta.magnitude;
    if (concealed && distance <= game.Settings.grassRevealDistance)
    {
        concealed = false;
        if (sprite != null) sprite.enabled = true;
        if (concealmentCover != null) concealmentCover.enabled = false;
        game.RevealAmbush();
    }
    if (windupRemaining > 0f)
    {
        windupRemaining = Mathf.Max(0f, windupRemaining - deltaTime);
        float pulse = 0.5f + 0.5f * Mathf.Sin((windupDuration - windupRemaining) * 22f);
        transform.localScale = baseScale * (1f + pulse * (isBoss ? 0.2f : 0.12f));
        if (sprite != null) sprite.color = Color.Lerp(baseColor, new Color(1f, 0.28f, 0.18f), pulse);
        if (windupRemaining <= 0f)
        {
            transform.localScale = baseScale;
            if (isBoss && isBossSlamWindup)
            {
                isBossSlamWindup = false;
                game.BossSlam(transform.position);
            }
            else
            {
                lungeRemaining = (isBoss ? game.Settings.bossLungeDistance : game.Settings.creatureLungeDistance) / Mathf.Max(0.1f, lungeSpeed);
            }
        }
        return;
    }
    if (lungeRemaining > 0f)
    {
        float step = Mathf.Min(lungeSpeed * deltaTime, lungeRemaining * lungeSpeed);
        Vector2 current = transform.position;
        Vector2 next = game.MoveCreature(current, lungeDirection * step);
        transform.position = new Vector3(next.x, next.y, -0.15f);
        lungeRemaining = Mathf.Max(0f, lungeRemaining - deltaTime);
        if ((next - current).sqrMagnitude < step * step * 0.25f) lungeRemaining = 0f;
        if (((Vector2)target.position - next).sqrMagnitude <= contactRange * contactRange)
        {
            game.SendMessage("DamagePlayer", attackDamage);
            lungeRemaining = 0f;
        }
        if (lungeRemaining <= 0f) transform.localScale = baseScale;
        if (sprite != null) sprite.color = flashTimer > 0f ? Color.white : baseColor;
        return;
    }
    if (distance < aggroDistance)
    {
        if (distance <= attackRange && attackCooldownRemaining <= 0f)
        {
            lungeDirection = distance > 0.01f ? delta / distance : Vector2.zero;
            attackCooldownRemaining = attackCooldownDuration;
            isBossSlamWindup = isBoss && nextBossAttackIsSlam;
            if (isBoss) nextBossAttackIsSlam = !nextBossAttackIsSlam;
            windupRemaining = windupDuration;
            return;
        }
        if (distance > contactRange * 0.8f)
        {
            Vector2 next = game.MoveCreature(transform.position, delta.normalized * speed * deltaTime);
            transform.position = new Vector3(next.x, next.y, -0.15f);
        }
    }
    if (sprite != null) sprite.color = flashTimer > 0f ? Color.white : baseColor;
}

public void TakeHit(int damage)
{
    if (damage <= 0 || health <= 0) return;
    if (concealed)
    {
        concealed = false;
        if (sprite != null) sprite.enabled = true;
        if (concealmentCover != null) concealmentCover.enabled = false;
        game.RevealAmbush();
    }
    health -= damage;
    flashTimer = 0.12f;
    windupRemaining = 0f;
    lungeRemaining = 0f;
    transform.localScale = baseScale;
    if (health <= 0 && game != null) game.SendMessage("DefeatCreature", this);
}
}
