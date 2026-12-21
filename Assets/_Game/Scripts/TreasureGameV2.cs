using System.Collections.Generic;
using UnityEngine;

public sealed class TreasureGameV2 : MonoBehaviour
{
    [SerializeField] TreasureCampaignSettings settings;
    public TreasureCampaignSettings Settings => settings;
        public int IslandCount => settings != null && settings.islandSizes != null && settings.islandSizes.Length > 0 ? settings.islandSizes.Length : 1;
public bool IsPlaying => result == TreasureRules.Result.Playing;
    public bool HasHarpoon => harpoonUnlocked;
    public int HarpoonAmmo => harpoonAmmo;
    public TreasureCreature AutoAimTarget => autoAimTarget;
    public int HarpoonDamage => currentHarpoonDamage;
    public bool IsChoosingUpgrade => awaitingUpgradeChoice;
    public float FacingAngle => Mathf.Atan2(facingDirection.y, facingDirection.x) * Mathf.Rad2Deg;

public void SetFacing(Vector2 direction)
{
    if (direction.sqrMagnitude <= 0.01f) return;
    facingDirection = direction.normalized;
    if (playerRenderer != null && Mathf.Abs(direction.x) > 0.01f)
        playerRenderer.flipX = direction.x < 0f;
}

    readonly HashSet<Vector2Int> walkable = new HashSet<Vector2Int>();
    readonly HashSet<Vector2Int> opened = new HashSet<Vector2Int>();
    readonly List<TreasureCreature> creatures = new List<TreasureCreature>();
    readonly List<TreasurePickup> pickups = new List<TreasurePickup>();
    readonly List<Vector2Int> ambushWaveCells = new List<Vector2Int>();
    readonly Dictionary<Vector2Int, SpriteRenderer> coverRenderers = new Dictionary<Vector2Int, SpriteRenderer>();
    Transform world, player;
    Camera gameCamera;
    Vector2 facingDirection = Vector2.right;
    TreasureRules.Result result;
        float dodgeCooldown, dodgeInvulnerability;
    SpriteRenderer playerRenderer;
    Color playerBaseColor = Color.white;
float remaining, digCooldown, attackCooldown, damageCooldown, toastTime;
    float islandElapsedTime, ambushWaveWarningRemaining;
    int ambushWavesSpawned;
    float harpoonCooldownRemaining;
    int harpoonAmmo, lastDisplayedHarpoonAmmo = -1;
    bool harpoonUnlocked;
    float currentDigRange, currentColdDistance;
    float heat;
    float detectorSignal, detectorNeedleAngle = -70f;
        int islandIndex, mapWidth, mapHeight;
    int activeTreasureCount, activeTreasureGoal, activeCreatureCount, activeThreatCount, activeThreatGoal;
    bool awaitingDeparture, awaitingUpgradeChoice, stageHasBoss;
    TreasureCreature boss, autoAimTarget;
    Transform nextDock;
    string stageTitleText;
int hearts, treasuresFound;
    int currentMaximumHearts, currentHarpoonDamage;
    int lastDisplayedSecond = -1, lastDisplayedHearts = -1, lastDisplayedTreasures = -1, lastDisplayedCreatures = -1, lastDisplayedThreatTotal = -1, lastDisplayedSignal = -1;
    string timeText, heartText, objectiveText, clueText, detectorState, detectorPercentText, detectorDirectionText, toastText, endText;
    Color clueColor;
    GUIStyle label, title, centered, small, choiceButton;

void Start()
{
    islandIndex = 0;
    currentMaximumHearts = settings.maximumHearts;
    currentHarpoonDamage = settings.harpoonDamage;
    hearts = settings.startingHearts;
    remaining = settings.campaignTimeLimit;
    currentDigRange = settings.digRange;
    currentColdDistance = settings.coldDistance;
    result = TreasureRules.Result.Playing;
    BuildRun();
}

bool IsLand(int x, int y)
{
    float dx = (x + 0.5f - mapWidth * 0.5f) / (mapWidth * 0.46f);
    float dy = (y + 0.5f - mapHeight * 0.5f) / (mapHeight * 0.46f);
    return dx * dx + dy * dy <= 1f;
}

    GameObject Place(GameObject prefab, Vector2Int cell, float z = 0f)
    {
        return Instantiate(prefab, new Vector3(cell.x + 0.5f, cell.y + 0.5f, z), Quaternion.identity, world);
    }

Color IslandTint(Color[] palette, Color fallback)
{
    return palette != null && islandIndex < palette.Length ? palette[islandIndex] : fallback;
}


void BuildRun()
{
    if (world != null)
    {
        world.gameObject.SetActive(false);
        Destroy(world.gameObject);
    }
    islandIndex = Mathf.Clamp(islandIndex, 0, IslandCount - 1);
    Vector2Int mapSize = settings.islandSizes != null && settings.islandSizes.Length > islandIndex ? settings.islandSizes[islandIndex] : new Vector2Int(settings.width, settings.height);
    mapWidth = Mathf.Max(24, mapSize.x);
    mapHeight = Mathf.Max(20, mapSize.y);
    activeTreasureCount = settings.islandTreasureCounts != null && settings.islandTreasureCounts.Length > islandIndex ? settings.islandTreasureCounts[islandIndex] : settings.treasureCount;
    int requiredChests = settings.islandRequiredTreasureCounts != null && settings.islandRequiredTreasureCounts.Length > islandIndex ? settings.islandRequiredTreasureCounts[islandIndex] : activeTreasureCount;
    activeTreasureGoal = Mathf.Clamp(requiredChests, 0, activeTreasureCount);
    activeCreatureCount = settings.islandCreatureCounts != null && settings.islandCreatureCounts.Length > islandIndex ? settings.islandCreatureCounts[islandIndex] : settings.creatureCount;
    stageHasBoss = islandIndex == IslandCount - 1 && settings.bossPrefab != null;
    string islandName = islandIndex == 0 ? "潮汐小灣" : islandIndex == 1 ? "椰林秘島" : islandIndex == 2 ? "風暴礁島" : "未知海岸";
    stageTitleText = "第 " + (islandIndex + 1) + " 座島嶼  |  " + islandName;
    world = new GameObject(stageTitleText).transform;
    walkable.Clear();
    opened.Clear();
    creatures.Clear();
    pickups.Clear();
    ambushWaveCells.Clear();
    coverRenderers.Clear();
    islandElapsedTime = 0f;
    ambushWaveWarningRemaining = 0f;
    ambushWavesSpawned = 0;
    treasuresForRun.Clear();
    treasuresForRun.Clear();
    boss = null;
    nextDock = null;
    awaitingDeparture = false;
    awaitingUpgradeChoice = false;
    var treasureCells = new List<Vector2Int>();
    var enemyCells = new List<Vector2Int>();
    var palmCells = new List<Vector2Int>();
    var grassCells = new List<Vector2Int>();
    var shallowReefCells = new List<Vector2Int>();
    var center = new Vector2Int(mapWidth / 2, mapHeight / 2);
    var rng = new System.Random(System.Environment.TickCount ^ (islandIndex + 1) * 7919);
    float terrainOffsetX = (float)rng.NextDouble() * 100f;
    float terrainOffsetY = (float)rng.NextDouble() * 100f;
    float safeRadius = Mathf.Min(settings.safeSpawnRadius, Mathf.Min(mapWidth, mapHeight) * 0.24f);
    float grassThreshold = settings.islandGrassThresholds != null && settings.islandGrassThresholds.Length > islandIndex ? settings.islandGrassThresholds[islandIndex] : settings.grassPatchThreshold;
    float rockThreshold = settings.islandRockThresholds != null && settings.islandRockThresholds.Length > islandIndex ? settings.islandRockThresholds[islandIndex] : settings.rockPatchThreshold;
    Color waterTint = IslandTint(settings.islandWaterTints, Color.white);
    Color sandTint = IslandTint(settings.islandSandTints, Color.white);
    Color grassTint = IslandTint(settings.islandGrassTints, Color.white);
    Color rockTint = IslandTint(settings.islandRockTints, Color.white);
    for (int y = 0; y < mapHeight; y++)
    for (int x = 0; x < mapWidth; x++)
    {
        var cell = new Vector2Int(x, y);
        bool land = IsLand(x, y);
        float spawnDistance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center.x + 0.5f, center.y + 0.5f));
        float patch = Mathf.PerlinNoise(x * settings.terrainPatchScale + terrainOffsetX, y * settings.terrainPatchScale + terrainOffsetY);
        bool safeCamp = spawnDistance < safeRadius;
        bool rock = land && !safeCamp && patch >= rockThreshold;
        bool grass = land && !safeCamp && patch >= grassThreshold && !rock;
        GameObject tile = Place(!land ? settings.waterPrefab : rock ? settings.rockPrefab : grass ? settings.grassPrefab : settings.sandPrefab, cell);
        if (tile != null)
        {
            SpriteRenderer tileRenderer = tile.GetComponent<SpriteRenderer>();
            if (tileRenderer != null) tileRenderer.color = !land ? waterTint : rock ? rockTint : grass ? grassTint : sandTint;
        }
        if (!land && (IsLand(x + 1, y) || IsLand(x - 1, y) || IsLand(x, y + 1) || IsLand(x, y - 1))) shallowReefCells.Add(cell);
        if (!land || rock) continue;
        walkable.Add(cell);
        if (grass) grassCells.Add(cell);
        if (spawnDistance >= safeRadius) treasureCells.Add(cell);
        if (spawnDistance > mapWidth * 0.18f) enemyCells.Add(cell);
        if (spawnDistance > mapWidth * 0.15f) palmCells.Add(cell);
    }
    int palmTarget = settings.islandPalmCounts != null && settings.islandPalmCounts.Length > islandIndex ? settings.islandPalmCounts[islandIndex] : settings.palmCount;
    var palmSpawns = TreasureRules.Place(palmCells, Mathf.Min(palmTarget, palmCells.Count), rng);
    for (int i = 0; i < palmSpawns.Count; i++)
    {
        Vector2Int cell = palmSpawns[i];
        walkable.Remove(cell);
        treasureCells.Remove(cell);
        enemyCells.Remove(cell);
        grassCells.Remove(cell);
        if (settings.palmPrefab != null) Place(settings.palmPrefab, cell, -0.25f);
    }
    var treasures = TreasureRules.PlaceSpaced(treasureCells, activeTreasureCount, settings.treasureSpacing, rng);
    treasuresForRun.AddRange(treasures);
    var treasureSet = new HashSet<Vector2Int>(treasures);
    enemyCells.RemoveAll(c => treasureSet.Contains(c));
    grassCells.RemoveAll(c => treasureSet.Contains(c) || !enemyCells.Contains(c));
    int coverTarget = settings.islandCoverCounts != null && settings.islandCoverCounts.Length > islandIndex ? settings.islandCoverCounts[islandIndex] : settings.palmCount;
    int ambushTarget = settings.islandAmbushCounts != null && settings.islandAmbushCounts.Length > islandIndex ? settings.islandAmbushCounts[islandIndex] : 0;
    var coverSpawns = TreasureRules.Place(grassCells, Mathf.Min(coverTarget, grassCells.Count), rng);
    int ambushCount = settings.grassCoverPrefab == null ? 0 : Mathf.Min(Mathf.Min(ambushTarget, activeCreatureCount), coverSpawns.Count);
    var ambushSpawns = TreasureRules.Place(coverSpawns, ambushCount, rng);
    var coverSet = new HashSet<Vector2Int>(coverSpawns);
    enemyCells.RemoveAll(c => coverSet.Contains(c));
    for (int i = 0; i < coverSpawns.Count; i++)
    {
        GameObject cover = Place(settings.grassCoverPrefab, coverSpawns[i], -0.32f);
        if (cover != null) coverRenderers[coverSpawns[i]] = cover.GetComponent<SpriteRenderer>();
        if (!ambushSpawns.Contains(coverSpawns[i])) ambushWaveCells.Add(coverSpawns[i]);
    }
    enemyCells.RemoveAll(c => treasureSet.Contains(c));
    enemyCells.RemoveAll(c => ambushSpawns.Contains(c));
    Vector2Int bossCell = center;
    if (stageHasBoss)
    {
        float farthest = -1f;
        bool foundBossCell = false;
        for (int i = 0; i < enemyCells.Count; i++)
        {
            Vector2Int cell = enemyCells[i];
            if (coverSet.Contains(cell)) continue;
            float distance = ((Vector2)(cell - center)).sqrMagnitude;
            if (distance <= farthest) continue;
            farthest = distance;
            bossCell = cell;
            foundBossCell = true;
        }
        if (!foundBossCell) stageHasBoss = false;
        else enemyCells.Remove(bossCell);
    }
    var enemySpawns = TreasureRules.Place(enemyCells, Mathf.Min(activeCreatureCount - ambushSpawns.Count, enemyCells.Count), rng);
    var occupiedCells = new HashSet<Vector2Int>(treasures);
    occupiedCells.UnionWith(palmSpawns);
    occupiedCells.UnionWith(coverSpawns);
    occupiedCells.UnionWith(ambushSpawns);
    occupiedCells.UnionWith(enemySpawns);
    if (stageHasBoss) occupiedCells.Add(bossCell);
    
    var nearLandmarkCells = new List<Vector2Int>();
var landmarkCells = new List<Vector2Int>();
    foreach (Vector2Int cell in walkable)
    {
        
        float centerDistanceSquared = ((Vector2)(cell - center)).sqrMagnitude;
        if (!occupiedCells.Contains(cell) && centerDistanceSquared > 9f && centerDistanceSquared < 36f) nearLandmarkCells.Add(cell);
if (occupiedCells.Contains(cell)) continue;
        if (((Vector2)(cell - center)).sqrMagnitude < (safeRadius + 2f) * (safeRadius + 2f)) continue;
        landmarkCells.Add(cell);
    }
    GameObject landmarkPrefab = settings.islandLandmarkPrefabs != null && settings.islandLandmarkPrefabs.Length > islandIndex ? settings.islandLandmarkPrefabs[islandIndex] : null;
    int landmarkTarget = settings.islandLandmarkCounts != null && settings.islandLandmarkCounts.Length > islandIndex ? settings.islandLandmarkCounts[islandIndex] : 0;
    bool shoreLandmarks = settings.islandLandmarksUseShore != null && islandIndex < settings.islandLandmarksUseShore.Length && settings.islandLandmarksUseShore[islandIndex];
    if (shoreLandmarks)
    {
        landmarkCells.Clear();
        nearLandmarkCells.Clear();
        for (int i = 0; i < shallowReefCells.Count; i++)
            if (!occupiedCells.Contains(shallowReefCells[i])) landmarkCells.Add(shallowReefCells[i]);
    }
    if (landmarkPrefab != null && landmarkTarget > 0 && nearLandmarkCells.Count > 0)
    {
        Vector2Int nearCell = TreasureRules.Place(nearLandmarkCells, 1, rng)[0];
        GameObject nearLandmark = Place(landmarkPrefab, nearCell, -0.45f);
        nearLandmark.transform.rotation = Quaternion.identity;
        float nearVariation = 0.9f + (float)rng.NextDouble() * 0.2f;
        nearLandmark.transform.localScale = Vector3.one * settings.landmarkScale * nearVariation;
        landmarkTarget--;
    }
    if (landmarkPrefab != null && landmarkTarget > 0)
    {
        var landmarkSpawns = TreasureRules.PlaceSpaced(landmarkCells, Mathf.Min(landmarkTarget, landmarkCells.Count), settings.landmarkSpacing, rng);
        for (int i = 0; i < landmarkSpawns.Count; i++)
        {
            GameObject landmark = Place(landmarkPrefab, landmarkSpawns[i], -0.45f);
            landmark.transform.rotation = Quaternion.identity;
            float variation = 0.9f + (float)rng.NextDouble() * 0.2f;
            landmark.transform.localScale = Vector3.one * settings.landmarkScale * variation;
        }
    }
    activeThreatCount = enemySpawns.Count + ambushSpawns.Count + (stageHasBoss ? 1 : 0);
    int requiredThreatCount = settings.islandRequiredThreatCounts != null && settings.islandRequiredThreatCounts.Length > islandIndex ? settings.islandRequiredThreatCounts[islandIndex] : activeThreatCount;
    activeThreatGoal = Mathf.Clamp(requiredThreatCount, 0, activeThreatCount);
    Vector3 playerStart = new Vector3(center.x + 0.5f, center.y + 0.5f, -1f);
    var avatar = Instantiate(settings.playerPrefab, playerStart, Quaternion.identity, world);
    player = avatar.transform;
    playerRenderer = avatar.GetComponent<SpriteRenderer>();
    if (playerRenderer != null) playerBaseColor = playerRenderer.color;
    avatar.GetComponent<TreasurePlayerV2>().BindGame(this);
    for (int i = 0; i < enemySpawns.Count; i++)
    {
        var crab = Place(settings.creaturePrefab, enemySpawns[i], -0.15f).GetComponent<TreasureCreature>();
        crab.Initialize(this, player, settings.creatureSpeed, settings.aggroDistance, settings.contactRange, settings.creatureHealth);
        creatures.Add(crab);
    }
    for (int i = 0; i < ambushSpawns.Count; i++)
    {
        var crab = Place(settings.creaturePrefab, ambushSpawns[i], -0.15f).GetComponent<TreasureCreature>();
        SpriteRenderer cover = coverRenderers.ContainsKey(ambushSpawns[i]) ? coverRenderers[ambushSpawns[i]] : null;
        crab.Initialize(this, player, settings.creatureSpeed, settings.aggroDistance, settings.contactRange, settings.creatureHealth, false, cover);
        creatures.Add(crab);
    }
    if (stageHasBoss)
    {
        boss = Place(settings.bossPrefab, bossCell, -0.2f).GetComponent<TreasureCreature>();
        boss.gameObject.name = "風暴礁王";
        boss.Initialize(this, player, settings.creatureSpeed, settings.aggroDistance, settings.contactRange, settings.bossHealth, true, null);
        creatures.Add(boss);
    }
    treasuresFound = 0;
    digCooldown = attackCooldown = damageCooldown = toastTime = 0f;
    dodgeCooldown = dodgeInvulnerability = 0f;
    result = TreasureRules.Result.Playing;
    endText = string.Empty;
    lastDisplayedSecond = lastDisplayedHearts = lastDisplayedTreasures = lastDisplayedCreatures = -1;
    lastDisplayedThreatTotal = -1;
    lastDisplayedSignal = -1;
    detectorNeedleAngle = -settings.detectorSweepDegrees * 0.5f;
    UpdateReadout();
    gameCamera = Camera.main;
    if (gameCamera != null) gameCamera.orthographicSize = settings.cameraSize;
    FollowPlayer();
}

public void Restart()
{
    islandIndex = 0;
    harpoonUnlocked = false;
    harpoonAmmo = 0;
    harpoonCooldownRemaining = 0f;
    currentMaximumHearts = settings.maximumHearts;
    currentHarpoonDamage = settings.harpoonDamage;
    hearts = settings.startingHearts;
    remaining = settings.campaignTimeLimit;
    currentDigRange = settings.digRange;
    currentColdDistance = settings.coldDistance;
    result = TreasureRules.Result.Playing;
    BuildRun();
}

    bool Fits(Vector2 p)
    {
        float r = settings.playerRadius;
        return walkable.Contains(Vector2Int.FloorToInt(p + new Vector2(r, r))) &&
               walkable.Contains(Vector2Int.FloorToInt(p + new Vector2(-r, r))) &&
               walkable.Contains(Vector2Int.FloorToInt(p + new Vector2(r, -r))) &&
               walkable.Contains(Vector2Int.FloorToInt(p - new Vector2(r, r)));
    }

    public void MovePlayer(Vector2 delta)
    {
        Vector2 p = player.position;
        Vector2 candidate = p + new Vector2(delta.x, 0f);
        if (Fits(candidate)) p = candidate;
        candidate = p + new Vector2(0f, delta.y);
        if (Fits(candidate)) p = candidate;
        player.position = new Vector3(p.x, p.y, -1f);
    }

public bool Dodge(Vector2 direction)
{
    if (!IsPlaying || dodgeCooldown > 0f) return false;
    if (direction.sqrMagnitude < 0.01f) direction = facingDirection;
    else direction.Normalize();
    Vector2 start = player.position;
    Vector2 current = start;
    int steps = Mathf.Max(1, Mathf.CeilToInt(settings.dodgeDistance / Mathf.Max(0.1f, settings.playerRadius)));
    Vector2 step = direction * (settings.dodgeDistance / steps);
    for (int i = 0; i < steps; i++)
    {
        Vector2 candidate = current + step;
        if (!Fits(candidate)) break;
        current = candidate;
    }
    if ((current - start).sqrMagnitude < 0.01f) return false;
    player.position = new Vector3(current.x, current.y, -1f);
    dodgeCooldown = settings.dodgeCooldown;
    dodgeInvulnerability = settings.dodgeInvulnerability;
    return true;
}


    public void Dig()
    {
        if (!IsPlaying || digCooldown > 0f) return;
        digCooldown = settings.digCooldown;
        Place(settings.dugPrefab, Vector2Int.FloorToInt(player.position), 0.2f);
        float rangeSq = currentDigRange * currentDigRange;
        foreach (var cell in treasuresForRun)
        {
            if (opened.Contains(cell)) continue;
            Vector2 chest = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
            if ((chest - (Vector2)player.position).sqrMagnitude > rangeSq) continue;
            opened.Add(cell);
            treasuresFound++;
            var visibleChest = Place(settings.chestPrefab, cell, -0.35f);
            visibleChest.name = "已發現的寶箱";
            DropItem(treasuresFound == 1 ? TreasureRules.Loot.PearlHarpoon : (TreasureRules.Loot)Random.Range(0, 4), chest);
            toastText = treasuresFound == 1 ? "找到珍珠魚叉！靠近即可拾取" : "找到寶箱！道具已掉落";
            toastTime = itemToastSeconds;
        }
        UpdateReadout();
        CheckResult();
    }

    readonly List<Vector2Int> treasuresForRun = new List<Vector2Int>();
    const float itemToastSeconds = 2.2f;

    void DropItem(TreasureRules.Loot kind, Vector2 position)
    {
        float z = -0.55f;
        GameObject pickupPrefab = kind == TreasureRules.Loot.PearlHarpoon && settings.harpoonPickupPrefab != null ? settings.harpoonPickupPrefab : settings.itemPrefab;
        var go = Instantiate(pickupPrefab, new Vector3(position.x, position.y, z), Quaternion.identity, world);
        var item = go.GetComponent<TreasurePickup>();
        Color tint = kind == TreasureRules.Loot.CoconutTonic ? new Color(0.45f, 0.9f, 0.55f) :
                     kind == TreasureRules.Loot.PearlSpade ? new Color(0.55f, 0.85f, 1f) :
                     kind == TreasureRules.Loot.PearlHarpoon ? new Color(0.25f, 0.95f, 1f) : new Color(1f, 0.82f, 0.38f);
        item.Initialize(kind, settings.pickupRange, tint);
        pickups.Add(item);
    }

    public bool Attack()
    {
        if (!IsPlaying || attackCooldown > 0f) return false;
        attackCooldown = settings.attackCooldown;
        float radiusSq = settings.attackRange * settings.attackRange;
        float minimumFacingDot = Mathf.Cos(settings.swingArcDegrees * 0.5f * Mathf.Deg2Rad);
        for (int i = creatures.Count - 1; i >= 0; i--)
        {
            var creature = creatures[i];
            if (creature == null) continue;
            Vector2 toCreature = (Vector2)creature.transform.position - (Vector2)player.position;
            if (toCreature.sqrMagnitude <= radiusSq && Vector2.Dot(toCreature.normalized, facingDirection) >= minimumFacingDot)
                creature.TakeHit(settings.attackDamage);
        }
        return true;
    }

public bool ProjectilePathOpen(Vector2 position)
{
    return walkable.Contains(Vector2Int.FloorToInt(position));
}

public bool TryHitCreature(Vector2 position, float radius, int damage)
{
    float radiusSquared = radius * radius;
    for (int i = creatures.Count - 1; i >= 0; i--)
    {
        TreasureCreature creature = creatures[i];
        if (creature == null) continue;
        if (((Vector2)creature.transform.position - position).sqrMagnitude > radiusSquared) continue;
        creature.TakeHit(damage);
        return true;
    }
    return false;
}

public bool FireHarpoon(Vector2 direction)
{
    if (!IsPlaying || !harpoonUnlocked || harpoonAmmo <= 0 || harpoonCooldownRemaining > 0f || settings.harpoonProjectilePrefab == null) return false;
    if (direction.sqrMagnitude < 0.0001f) direction = facingDirection;
    direction.Normalize();
    Vector2 origin = (Vector2)player.position + direction * 0.55f;
    float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    GameObject shot = Instantiate(settings.harpoonProjectilePrefab, new Vector3(origin.x, origin.y, -0.32f), Quaternion.Euler(0f, 0f, angle), world);
    TreasureProjectile projectile = shot.GetComponent<TreasureProjectile>();
    if (projectile == null)
    {
        Destroy(shot);
        return false;
    }
    projectile.Initialize(this, direction, autoAimTarget);
    harpoonAmmo--;
    harpoonCooldownRemaining = settings.harpoonCooldown;
    toastText = "魚叉已發射｜剩餘 " + harpoonAmmo + " 發";
    toastTime = itemToastSeconds;
    UpdateReadout();
    return true;
}



void DamagePlayer(int damage)
{
    if (!IsPlaying || damageCooldown > 0f || dodgeInvulnerability > 0f) return;
    damageCooldown = settings.damageCooldown;
    hearts -= Mathf.Max(1, damage);
    toastText = damage > 1 ? "首領震地！-" + damage + " 點生命" : "受到攻擊！注意生命值";
    toastTime = itemToastSeconds;
    if (hearts <= 0) End(TreasureRules.Result.Lost, "生命值歸零");
    UpdateReadout();
}

void DefeatCreature(TreasureCreature creature)
{
    if (creature == null || !creatures.Remove(creature)) return;
    bool wasBoss = creature.IsBoss;
    Vector2 spot = creature.transform.position;
    if (wasBoss) boss = null;
    autoAimTarget = null;
    Destroy(creature.gameObject);
    if (wasBoss || Random.value <= settings.creatureDropChance)
        DropItem(TreasureRules.Loot.CoconutTonic, spot);
    toastText = wasBoss ? "首領已擊敗！" : "螃蟹已擊敗";
    toastTime = itemToastSeconds;
    UpdateReadout();
    CheckResult();
}

    void CollectPickup(TreasurePickup item)
    {
        switch (item.Kind)
        {
            case TreasureRules.Loot.CoconutTonic:
                hearts = Mathf.Min(currentMaximumHearts, hearts + 1);
                toastText = "椰子藥劑：生命 +1";
                break;
            case TreasureRules.Loot.PearlSpade:
                currentDigRange += settings.digUpgrade;
                toastText = "珍珠鏟：挖掘範圍提升";
                break;
            case TreasureRules.Loot.PearlHarpoon:
                harpoonUnlocked = true;
                int ammoBeforePickup = harpoonAmmo;
                harpoonAmmo = Mathf.Min(settings.harpoonMaxAmmo, harpoonAmmo + settings.harpoonAmmoPerPickup);
                toastText = harpoonAmmo > ammoBeforePickup ? "珍珠魚叉：彈藥 +" + (harpoonAmmo - ammoBeforePickup) + " 發" : "魚叉彈藥已滿";
                break;
            default:
                currentColdDistance += settings.compassUpgrade;
                toastText = "潮汐羅盤：偵測距離提升";
                break;
        }
        toastTime = itemToastSeconds;
        pickups.Remove(item);
        Destroy(item.gameObject);
        UpdateReadout();
    }

    void CheckPickups()
    {
        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            var item = pickups[i];
            if (item == null) { pickups.RemoveAt(i); continue; }
            item.Bob(Mathf.Sin(Time.time * settings.itemBobSpeed) * 0.08f);
            if (((Vector2)item.transform.position - (Vector2)player.position).sqrMagnitude <= settings.pickupRange * settings.pickupRange)
                CollectPickup(item);
        }
    }

void CheckResult()
{
    if (awaitingDeparture) return;
    int defeated = Mathf.Max(0, activeThreatCount - creatures.Count);
    int mandatoryThreatsRemaining = TreasureRules.RequiredThreatsRemaining(defeated, activeThreatGoal, stageHasBoss, boss != null);
    if (TreasureRules.Evaluate(treasuresFound, activeTreasureGoal, mandatoryThreatsRemaining, hearts, remaining) == TreasureRules.Result.Won)
        CompleteIsland();
}

    void End(TreasureRules.Result finalResult, string message)
    {
        result = finalResult;
        endText = message;
        foreach (var creature in creatures)
            if (creature != null) creature.enabled = false;
    }

void Update()
{
    if (result != TreasureRules.Result.Playing) return;
    float deltaTime = Time.deltaTime;
    if (!awaitingUpgradeChoice) remaining = Mathf.Max(0f, remaining - deltaTime);
    digCooldown = Mathf.Max(0f, digCooldown - deltaTime);
    attackCooldown = Mathf.Max(0f, attackCooldown - deltaTime);
    damageCooldown = Mathf.Max(0f, damageCooldown - deltaTime);
    dodgeCooldown = Mathf.Max(0f, dodgeCooldown - deltaTime);
    dodgeInvulnerability = Mathf.Max(0f, dodgeInvulnerability - deltaTime);
    harpoonCooldownRemaining = Mathf.Max(0f, harpoonCooldownRemaining - deltaTime);
    toastTime = Mathf.Max(0f, toastTime - deltaTime);
    if (playerRenderer != null)
    {
        if (dodgeInvulnerability > 0f)
        {
            float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * 28f);
            playerRenderer.color = Color.Lerp(playerBaseColor, new Color(0.38f, 0.88f, 1f), flash);
        }
        else playerRenderer.color = playerBaseColor;
    }
    CheckPickups();
    UpdateAmbushWaves(deltaTime);
    UpdateReadout();
    float targetNeedle = Mathf.Lerp(-settings.detectorSweepDegrees * 0.5f, settings.detectorSweepDegrees * 0.5f, detectorSignal);
    detectorNeedleAngle = Mathf.MoveTowards(detectorNeedleAngle, targetNeedle, settings.detectorNeedleSpeed * deltaTime);
    if (awaitingDeparture && !awaitingUpgradeChoice && nextDock != null && ((Vector2)player.position - (Vector2)nextDock.position).sqrMagnitude <= settings.dockTriggerRadius * settings.dockTriggerRadius)
    {
        AdvanceIsland();
        return;
    }
    FollowPlayer();
    if (remaining <= 0f) End(TreasureRules.Result.Lost, "時間到了");
}

void UpdateAmbushWaves(float deltaTime)
{
    if (settings == null || awaitingDeparture || awaitingUpgradeChoice || ambushWaveCells.Count == 0) return;
    islandElapsedTime += deltaTime;
    if (ambushWaveWarningRemaining > 0f)
    {
        ambushWaveWarningRemaining = Mathf.Max(0f, ambushWaveWarningRemaining - deltaTime);
        if (ambushWaveWarningRemaining <= 0f) SpawnAmbushWave();
        return;
    }
    if (!TreasureRules.IsAmbushWaveDue(islandElapsedTime, ambushWavesSpawned, settings.maxAmbushWaves, settings.ambushWaveFirstDelay, settings.ambushWaveInterval)) return;
    ambushWaveWarningRemaining = Mathf.Max(0.5f, settings.ambushWaveWarningDuration);
    toastText = "潮汐預警！草叢裡有異動";
    toastTime = ambushWaveWarningRemaining;
}

void SpawnAmbushWave()
{
    int waveSize = Mathf.Max(1, settings.ambushWaveSize + Mathf.Min(2, islandIndex));
    int spawned = 0;
    float minimumDistanceSquared = settings.ambushWaveMinimumSpawnDistance * settings.ambushWaveMinimumSpawnDistance;
    for (int waveIndex = 0; waveIndex < waveSize && ambushWaveCells.Count > 0; waveIndex++)
    {
        int safeIndex = -1, fallbackIndex = -1;
        float farthestSafeDistance = -1f, farthestDistance = -1f;
        for (int cellIndex = 0; cellIndex < ambushWaveCells.Count; cellIndex++)
        {
            Vector2 candidate = new Vector2(ambushWaveCells[cellIndex].x + 0.5f, ambushWaveCells[cellIndex].y + 0.5f);
            bool occupied = false;
            for (int creatureIndex = 0; creatureIndex < creatures.Count; creatureIndex++)
            {
                TreasureCreature existing = creatures[creatureIndex];
                if (existing != null && ((Vector2)existing.transform.position - candidate).sqrMagnitude < 1.44f) { occupied = true; break; }
            }
            if (occupied) continue;
            float distanceSquared = (candidate - (Vector2)player.position).sqrMagnitude;
            if (distanceSquared > farthestDistance) { farthestDistance = distanceSquared; fallbackIndex = cellIndex; }
            if (distanceSquared >= minimumDistanceSquared && distanceSquared > farthestSafeDistance) { farthestSafeDistance = distanceSquared; safeIndex = cellIndex; }
        }
        int chosenIndex = safeIndex >= 0 ? safeIndex : fallbackIndex;
        if (chosenIndex < 0) break;
        Vector2Int spawnCell = ambushWaveCells[chosenIndex];
        ambushWaveCells.RemoveAt(chosenIndex);
        SpriteRenderer cover = coverRenderers.TryGetValue(spawnCell, out SpriteRenderer foundCover) ? foundCover : null;
        GameObject creatureObject = Place(settings.creaturePrefab, spawnCell, -0.15f);
        TreasureCreature creature = creatureObject != null ? creatureObject.GetComponent<TreasureCreature>() : null;
        if (creature == null) { if (creatureObject != null) Destroy(creatureObject); continue; }
        creature.Initialize(this, player, settings.creatureSpeed, settings.aggroDistance, settings.contactRange, settings.creatureHealth, false, cover);
        creatures.Add(creature);
        activeThreatCount++;
        spawned++;
    }
    ambushWavesSpawned++;
    ambushWaveWarningRemaining = 0f;
    toastText = spawned > 0 ? "草叢突襲！敵人現身（第 " + ambushWavesSpawned + " 波）" : "潮汐警報解除";
    toastTime = itemToastSeconds;
    UpdateReadout();
}

void FollowPlayer()
{
    if (gameCamera == null || player == null) return;
    float halfHeight = gameCamera.orthographicSize;
    float halfWidth = halfHeight * gameCamera.aspect;
    float x = Mathf.Clamp(player.position.x, halfWidth, mapWidth - halfWidth);
    float y = Mathf.Clamp(player.position.y, halfHeight, mapHeight - halfHeight);
    gameCamera.transform.position = new Vector3(x, y, -10f);
}

void UpdateReadout()
{
    int shownSecond = Mathf.CeilToInt(remaining);
    if (shownSecond != lastDisplayedSecond)
    {
        lastDisplayedSecond = shownSecond;
        timeText = "時間  " + (shownSecond / 60).ToString("00") + ":" + (shownSecond % 60).ToString("00");
    }
    if (hearts != lastDisplayedHearts)
    {
        lastDisplayedHearts = hearts;
        heartText = "生命  " + hearts + " / " + currentMaximumHearts;
    }
    int defeated = Mathf.Max(0, activeThreatCount - creatures.Count);
    if (treasuresFound != lastDisplayedTreasures || defeated != lastDisplayedCreatures || activeThreatCount != lastDisplayedThreatTotal || harpoonAmmo != lastDisplayedHarpoonAmmo)
    {
        lastDisplayedTreasures = treasuresFound;
        lastDisplayedCreatures = defeated;
        lastDisplayedThreatTotal = activeThreatCount;
        lastDisplayedHarpoonAmmo = harpoonAmmo;
        int optionalFound = Mathf.Max(0, treasuresFound - activeTreasureGoal);
        int bonusLeft = Mathf.Max(0, activeTreasureCount - activeTreasureGoal - optionalFound);
        int extraThreatsDefeated = Mathf.Max(0, defeated - activeThreatGoal);
        int extraThreatsLeft = Mathf.Max(0, activeThreatCount - activeThreatGoal - extraThreatsDefeated);
        objectiveText = "寶箱 " + treasuresFound + "/" + activeTreasureGoal;
        if (bonusLeft > 0) objectiveText += "（+" + bonusLeft + "額外）";
        else if (optionalFound > 0) objectiveText += "（額外已找到）";
        objectiveText += "　敵人 " + defeated + "/" + activeThreatGoal;
        if (extraThreatsLeft > 0) objectiveText += "（+" + extraThreatsLeft + "可略過）";
        else if (extraThreatsDefeated > 0) objectiveText += "（額外已清除）";
    }
    float nearest = float.PositiveInfinity;
    Vector2 nearestDirection = Vector2.zero;
    foreach (var cell in treasuresForRun)
    {
        if (opened.Contains(cell)) continue;
        Vector2 toTreasure = new Vector2(cell.x + 0.5f, cell.y + 0.5f) - (Vector2)player.position;
        float distance = toTreasure.magnitude;
        if (distance >= nearest) continue;
        nearest = distance;
        nearestDirection = toTreasure;
    }
    detectorSignal = TreasureRules.Heat(nearest, currentColdDistance);
    if (float.IsPositiveInfinity(nearest)) detectorDirectionText = "無";
    else
    {
        float bearing = Mathf.Repeat(Mathf.Atan2(nearestDirection.y, nearestDirection.x) * Mathf.Rad2Deg, 360f);
        int sector = Mathf.RoundToInt(bearing / 45f) % 8;
        switch (sector)
        {
            case 0: detectorDirectionText = "東"; break;
            case 1: detectorDirectionText = "東北"; break;
            case 2: detectorDirectionText = "北"; break;
            case 3: detectorDirectionText = "西北"; break;
            case 4: detectorDirectionText = "西"; break;
            case 5: detectorDirectionText = "西南"; break;
            case 6: detectorDirectionText = "南"; break;
            default: detectorDirectionText = "東南"; break;
        }
    }
    int signalPercent = Mathf.RoundToInt(detectorSignal * 100f);
    if (signalPercent != lastDisplayedSignal)
    {
        lastDisplayedSignal = signalPercent;
        detectorPercentText = signalPercent.ToString("000") + "%";
    }
    if (detectorSignal >= settings.detectorStrongThreshold) detectorState = "強烈金屬訊號";
    else if (detectorSignal >= settings.detectorWeakThreshold) detectorState = "偵測到金屬";
    else detectorState = "掃描中";
}

void OnGUI()
{
    if (label == null)
    {
        Font cjkFont = Resources.Load<Font>("Fonts/NotoSansTC");
        label = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            normal = { textColor = Color.white }
        };
        title = new GUIStyle(label) { fontSize = 31, fontStyle = FontStyle.Bold };
        centered = new GUIStyle(title) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
        small = new GUIStyle(label) { fontSize = 18, fontStyle = FontStyle.Bold };
        choiceButton = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true, clipping = TextClipping.Clip };
        if (cjkFont != null)
        {
            label.font = cjkFont;
            title.font = cjkFont;
            centered.font = cjkFont;
            small.font = cjkFont;
            choiceButton.font = cjkFont;
        }
        choiceButton.normal.textColor = Color.white;
        choiceButton.hover.textColor = Color.white;
    }
    Matrix4x4 old = GUI.matrix;
    float uiScale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
    float uiOffsetX = (Screen.width - 1920f * uiScale) * 0.5f;
    float uiOffsetY = (Screen.height - 1080f * uiScale) * 0.5f;
    GUI.matrix = Matrix4x4.TRS(new Vector3(uiOffsetX, uiOffsetY, 0f), Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
    Color panel = new Color(0.055f, 0.105f, 0.13f, 0.97f);
    Color card = new Color(0.12f, 0.2f, 0.22f, 1f);
    DrawBox(new Rect(24, 18, 1872, 94), panel);
    DrawBox(new Rect(24, 18, 7, 94), new Color(0.88f, 0.67f, 0.3f));
    GUI.Label(new Rect(48, 24, 560, 45), stageTitleText ?? "島嶼遠征", title);
    GUI.Label(new Rect(50, 66, 620, 38), objectiveText ?? string.Empty, label);
    DrawBox(new Rect(680, 31, 250, 62), card);
    DrawBox(new Rect(680, 31, 5, 62), new Color(0.87f, 0.31f, 0.32f));
    GUI.Label(new Rect(705, 43, 215, 38), heartText ?? string.Empty, label);
    DrawBox(new Rect(950, 31, 245, 62), card);
    GUI.Label(new Rect(974, 43, 205, 38), timeText ?? string.Empty, label);
    DrawDetector();
    DrawAutoAimMarker();
    DrawBox(new Rect(24, 1006, 1872, 54), panel);
    DrawBox(new Rect(48, 1015, 112, 34), new Color(0.19f, 0.29f, 0.3f));
    GUI.Label(new Rect(58, 1014, 95, 36), "W A S D", small);
    GUI.Label(new Rect(172, 1014, 290, 36), "移動", label);
    DrawBox(new Rect(485, 1015, 110, 34), new Color(0.19f, 0.29f, 0.3f));
    GUI.Label(new Rect(497, 1014, 95, 36), "右鍵", small);
    GUI.Label(new Rect(612, 1014, 190, 36), "挖掘", label);
    DrawBox(new Rect(840, 1015, 80, 34), new Color(0.19f, 0.29f, 0.3f));
    GUI.Label(new Rect(845, 1014, 70, 36), "左鍵", small);
    GUI.Label(new Rect(930, 1014, 270, 36), harpoonUnlocked && harpoonAmmo > 0 ? "魚叉射擊 x" + harpoonAmmo : "揮鏟攻擊", label);
    DrawBox(new Rect(1210, 1015, 80, 34), new Color(0.19f, 0.29f, 0.3f));
    GUI.Label(new Rect(1218, 1014, 70, 36), "SHIFT", small);
    GUI.Label(new Rect(1302, 1014, 130, 36), "閃避", label);
    GUI.Label(new Rect(1450, 1014, 175, 36), harpoonUnlocked && harpoonAmmo > 0 ? "自動瞄準 " + settings.harpoonAutoAimRange.ToString("0") : "游標瞄準", small);
    DrawBox(new Rect(1640, 1015, 56, 34), new Color(0.19f, 0.29f, 0.3f));
    GUI.Label(new Rect(1656, 1014, 45, 36), "R", small);
    GUI.Label(new Rect(1710, 1014, 170, 36), "重新開始", label);
    if (awaitingUpgradeChoice)
    {
        DrawBox(new Rect(390, 258, 1140, 458), new Color(0.055f, 0.105f, 0.13f, 0.99f));
        DrawBox(new Rect(390, 258, 8, 458), new Color(0.88f, 0.67f, 0.3f));
        GUI.Label(new Rect(430, 282, 1060, 55), "島嶼探索完成｜選擇一件遺物", centered);
        GUI.Label(new Rect(430, 338, 1060, 38), "升級效果會保留至本次遠征結束", centered);
        if (GUI.Button(new Rect(430, 400, 330, 230), "海潮之心\n生命上限 +" + settings.rewardMaxHeartIncrease + "\n恢復生命 +" + settings.rewardHealAmount, choiceButton)) ChooseUpgrade(0);
        if (GUI.Button(new Rect(795, 400, 330, 230), "深掘鏟\n挖掘範圍 +" + settings.digUpgrade.ToString("0.00"), choiceButton)) ChooseUpgrade(1);
        if (GUI.Button(new Rect(1160, 400, 330, 230), "珍珠校準\n魚叉傷害 +" + settings.rewardHarpoonDamageIncrease + "\n補滿魚叉彈藥", choiceButton)) ChooseUpgrade(2);
    }
    if (awaitingDeparture && !awaitingUpgradeChoice)
    {
        DrawBox(new Rect(500, 126, 920, 70), new Color(0.04f, 0.24f, 0.28f, 0.96f));
        GUI.Label(new Rect(515, 140, 890, 48), "帆船已準備好｜前往岸邊登船", centered);
    }
    else if (boss != null)
    {
        DrawBossBar();
        DrawBossSlamWarning();
    }
    if (toastTime > 0f && !awaitingUpgradeChoice && !string.IsNullOrEmpty(toastText))
        GUI.Label(new Rect(530, 930, 860, 50), toastText, centered);
    if (!IsPlaying)
    {
        DrawBox(new Rect(0, 0, 1920, 1080), new Color(0.04f, 0.08f, 0.1f, 0.62f));
        DrawBox(new Rect(575, 335, 770, 385), panel);
        GUI.Label(new Rect(590, 385, 740, 70), endText, centered);
        GUI.Label(new Rect(590, 485, 740, 105), objectiveText, centered);
        GUI.Label(new Rect(590, 590, 740, 58), "按 R 重新出發", centered);
    }
    GUI.matrix = old;
}

    static void DrawBox(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }


void DrawDetector()
{
    DrawBox(new Rect(1260, 26, 610, 68), new Color(0.105f, 0.17f, 0.19f));
    DrawBox(new Rect(1260, 26, 5, 68), new Color(0.26f, 0.75f, 0.72f));
    GUI.Label(new Rect(1280, 29, 235, 26), "金屬探測器", small);
    GUI.Label(new Rect(1515, 29, 220, 26), detectorState ?? "掃描中", small);
    DrawBox(new Rect(1282, 64, 250, 20), new Color(0.035f, 0.08f, 0.09f));
    int litSegments = Mathf.CeilToInt(detectorSignal * 8f);
    for (int i = 0; i < 8; i++)
    {
        Color off = new Color(0.19f, 0.29f, 0.3f);
        Color on = Color.Lerp(new Color(0.28f, 0.82f, 0.83f), new Color(1f, 0.65f, 0.22f), i / 7f);
        DrawBox(new Rect(1287 + i * 29, 67, 23, 14), i < litSegments ? on : off);
    }
    GUI.Label(new Rect(1520, 61, 75, 25), detectorPercentText ?? "000%", small);
    GUI.Label(new Rect(1598, 61, 35, 25), "方向", small);
    GUI.Label(new Rect(1634, 61, 58, 25), detectorDirectionText ?? "無", small);
    DrawBox(new Rect(1774, 30, 76, 60), new Color(0.035f, 0.08f, 0.09f));
    Vector2 pivot = new Vector2(1812, 72);
    Matrix4x4 baseMatrix = GUI.matrix;
    for (int i = 0; i <= 8; i++)
    {
        float angle = Mathf.Lerp(-settings.detectorSweepDegrees * 0.5f, settings.detectorSweepDegrees * 0.5f, i / 8f);
        GUIUtility.RotateAroundPivot(-angle, pivot);
        DrawBox(new Rect(pivot.x - 1f, pivot.y - 26f, 2f, 7f), new Color(0.49f, 0.63f, 0.62f));
        GUI.matrix = baseMatrix;
    }
    GUIUtility.RotateAroundPivot(-detectorNeedleAngle, pivot);
    DrawBox(new Rect(pivot.x - 2f, pivot.y - 25f, 4f, 26f), new Color(1f, 0.72f, 0.28f));
    GUI.matrix = baseMatrix;
    DrawBox(new Rect(pivot.x - 4f, pivot.y - 4f, 8f, 8f), new Color(0.92f, 0.79f, 0.48f));
}

public void RevealAmbush()
{
    toastText = "伏擊！草叢裡有異動";
    toastTime = itemToastSeconds;
}

public void BossSlam(Vector2 source)
{
    if (!IsPlaying || player == null) return;
    float radius = settings.bossShockwaveRadius;
    bool playerCaught = ((Vector2)player.position - source).sqrMagnitude <= radius * radius;
    if (playerCaught) DamagePlayer(settings.bossDamage);
    else
    {
        toastText = "震波落空，保持移動！";
        toastTime = itemToastSeconds;
    }
}



public Vector2 MoveCreature(Vector2 position, Vector2 delta)
{
    Vector2 moved = position;
    Vector2 candidate = moved + new Vector2(delta.x, 0f);
    if (Fits(candidate)) moved = candidate;
    candidate = moved + new Vector2(0f, delta.y);
    if (Fits(candidate)) moved = candidate;
    return moved;
}


public void AdvanceIsland()
{
    if (!awaitingDeparture || islandIndex + 1 >= IslandCount) return;
    islandIndex++;
    BuildRun();
    toastText = "啟航前往下一座島嶼";
    toastTime = 2.5f;
}


void CompleteIsland()
{
    if (awaitingDeparture || result != TreasureRules.Result.Playing) return;
    if (islandIndex >= IslandCount - 1)
    {
        End(TreasureRules.Result.Won, "群島已解放！");
        return;
    }
    if (settings.dockPrefab == null)
    {
        End(TreasureRules.Result.Lost, "找不到前往下一座島的帆船");
        return;
    }
    Vector2 start = new Vector2(mapWidth * 0.5f, mapHeight * 0.5f);
    Vector2 shore = new Vector2(mapWidth * 0.5f, 2.5f);
    float minimumDistance = settings.safeSpawnRadius + 2f;
    float bestScore = float.PositiveInfinity;
    Vector2Int dockCell = Vector2Int.zero;
    bool found = false;
    foreach (Vector2Int cell in walkable)
    {
        Vector2 position = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
        if ((position - start).sqrMagnitude < minimumDistance * minimumDistance) continue;
        float score = (position - shore).sqrMagnitude;
        if (score >= bestScore) continue;
        bestScore = score;
        dockCell = cell;
        found = true;
    }
    if (!found)
    {
        End(TreasureRules.Result.Lost, "找不到安全的岸邊路線");
        return;
    }
    nextDock = Place(settings.dockPrefab, dockCell, -0.3f).transform;
    awaitingDeparture = true;
    awaitingUpgradeChoice = true;
    toastText = "島嶼完成！前往帆船登船";
    toastTime = 4f;
    UpdateReadout();
}


void DrawBossBar()
{
    if (boss == null) return;
    float healthRatio = Mathf.Clamp01((float)boss.Health / settings.bossHealth);
    DrawBox(new Rect(700, 126, 520, 64), new Color(0.09f, 0.12f, 0.15f, 0.96f));
    GUI.Label(new Rect(718, 129, 480, 25), "風暴礁王  " + boss.Health + " / " + settings.bossHealth, small);
    DrawBox(new Rect(720, 159, 480, 14), new Color(0.035f, 0.05f, 0.07f));
    DrawBox(new Rect(720, 159, 480f * healthRatio, 14), new Color(0.9f, 0.25f, 0.19f));
    GUI.Label(new Rect(720, 173, 480, 22), "交替使用衝鋒與震波", small);
}

void DrawBossSlamWarning()
{
    if (boss == null || !boss.IsChargingSlam || gameCamera == null) return;
    Vector3 screen = gameCamera.WorldToScreenPoint(boss.transform.position);
    float centerX = screen.x / Screen.width * 1920f;
    float centerY = (Screen.height - screen.y) / Screen.height * 1080f;
    float radiusPixels = settings.bossShockwaveRadius * 1080f / (gameCamera.orthographicSize * 2f);
    Color warning = new Color(1f, 0.31f, 0.18f, 0.96f);
    for (int i = 0; i < 32; i++)
    {
        float angle = i * Mathf.PI * 2f / 32f;
        float pulse = 0.94f + 0.06f * Mathf.Sin(Time.time * 12f + i * 0.35f);
        float x = centerX + Mathf.Cos(angle) * radiusPixels * pulse;
        float y = centerY + Mathf.Sin(angle) * radiusPixels * pulse;
        DrawBox(new Rect(x - 5f, y - 5f, 10f, 10f), warning);
    }
    GUI.Label(new Rect(centerX - 270f, centerY - radiusPixels - 44f, 540f, 36f), "震地衝擊！快閃開", centered);
}



void ChooseUpgrade(int choice)
{
    if (!awaitingUpgradeChoice) return;
    switch (choice)
    {
        case 0:
            currentMaximumHearts += settings.rewardMaxHeartIncrease;
            hearts = Mathf.Min(currentMaximumHearts, hearts + settings.rewardHealAmount);
            toastText = "海潮之心：生命上限 +" + settings.rewardMaxHeartIncrease + " 點";
            break;
        case 1:
            currentDigRange += settings.digUpgrade;
            toastText = "深掘鏟：挖掘範圍 +" + settings.digUpgrade.ToString("0.00");
            break;
        case 2:
            currentHarpoonDamage += settings.rewardHarpoonDamageIncrease;
            harpoonAmmo = Mathf.Min(settings.harpoonMaxAmmo, harpoonAmmo + settings.harpoonAmmoPerPickup);
            toastText = "珍珠校準：魚叉傷害 +" + currentHarpoonDamage + "  彈藥 " + harpoonAmmo;
            break;
        default:
            return;
    }
    awaitingUpgradeChoice = false;
    toastTime = itemToastSeconds;
    UpdateReadout();
}


void DrawAutoAimMarker()
{
    if (autoAimTarget == null || gameCamera == null || !harpoonUnlocked || harpoonAmmo <= 0) return;
    Vector3 screen = gameCamera.WorldToScreenPoint(autoAimTarget.transform.position);
    if (screen.z <= 0f) return;
    float x = screen.x / Screen.width * 1920f;
    float y = (Screen.height - screen.y) / Screen.height * 1080f;
    float edge = 22f;
    float arm = 14f;
    float thickness = 4f;
    float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 9f);
    Color marker = new Color(0.26f, 0.96f, 1f, pulse);
    DrawBox(new Rect(x - edge, y - edge, arm, thickness), marker);
    DrawBox(new Rect(x - edge, y - edge, thickness, arm), marker);
    DrawBox(new Rect(x + edge - arm, y - edge, arm, thickness), marker);
    DrawBox(new Rect(x + edge - thickness, y - edge, thickness, arm), marker);
    DrawBox(new Rect(x - edge, y + edge - thickness, arm, thickness), marker);
    DrawBox(new Rect(x - edge, y + edge - arm, thickness, arm), marker);
    DrawBox(new Rect(x + edge - arm, y + edge - thickness, arm, thickness), marker);
    DrawBox(new Rect(x + edge - thickness, y + edge - arm, thickness, arm), marker);
    GUI.Label(new Rect(x - 42f, y - 52f, 84f, 22f), "生命偏低", small);
}



public TreasureCreature FindHarpoonTarget(Vector2 origin)
{
    autoAimTarget = null;
    if (!IsPlaying || !harpoonUnlocked || harpoonAmmo <= 0 || settings == null) return null;
    float range = Mathf.Max(0f, settings.harpoonAutoAimRange);
    float rangeSquared = range * range;
    int bestHealth = int.MaxValue;
    float bestDistanceSquared = float.PositiveInfinity;
    for (int i = 0; i < creatures.Count; i++)
    {
        TreasureCreature candidate = creatures[i];
        if (candidate == null || candidate.Health <= 0 || candidate.IsConcealed) continue;
        Vector2 candidatePosition = candidate.transform.position;
        float distanceSquared = (candidatePosition - origin).sqrMagnitude;
        if (distanceSquared > rangeSquared || !HasClearHarpoonPath(origin, candidatePosition)) continue;
        if (!TreasureRules.IsBetterAimTarget(candidate.Health, distanceSquared, bestHealth, bestDistanceSquared)) continue;
        autoAimTarget = candidate;
        bestHealth = candidate.Health;
        bestDistanceSquared = distanceSquared;
    }
    return autoAimTarget;
}

public void ClearHarpoonTarget()
{
    autoAimTarget = null;
}

bool HasClearHarpoonPath(Vector2 origin, Vector2 destination)
{
    Vector2 delta = destination - origin;
    float distance = delta.magnitude;
    int steps = Mathf.Max(1, Mathf.CeilToInt(distance / Mathf.Max(0.1f, settings.playerRadius)));
    for (int i = 1; i < steps; i++)
    {
        Vector2 sample = origin + delta * (i / (float)steps);
        if (!walkable.Contains(Vector2Int.FloorToInt(sample))) return false;
    }
    return true;
}
}
