using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class TreasureHarpoonPlayModeTests
{
    [UnityTest]
    public IEnumerator AutoAimHarpoonTracksTargetAndDealsDamage()
    {
        var settings = ScriptableObject.CreateInstance<TreasureCampaignSettings>();
        settings.harpoonRange = 8f;
        settings.harpoonProjectileSpeed = 3f;
        settings.harpoonGuidanceTurnSpeed = 720f;
        settings.harpoonHitRadius = 0.4f;
        settings.harpoonAutoAimRange = 5f;
        settings.harpoonCooldown = 1f;

        var gameObject = new GameObject("Play Mode Harpoon Test Game");
        var game = gameObject.AddComponent<TreasureGameV2>();
        game.enabled = false;
        SetPrivateField(game, "settings", settings);
        SetPrivateField(game, "result", TreasureRules.Result.Playing);

        var world = new GameObject("Play Mode Harpoon Test World");
        var player = new GameObject("Play Mode Harpoon Test Player");
        SetPrivateField(game, "world", world.transform);
        SetPrivateField(game, "player", player.transform);

        var projectilePrefab = new GameObject("Play Mode Harpoon Test Projectile");
        projectilePrefab.AddComponent<TreasureProjectile>();
        settings.harpoonProjectilePrefab = projectilePrefab;

        var targetObject = new GameObject("Play Mode Harpoon Test Target");
        targetObject.transform.position = new Vector3(0.55f, 2f, 0f);
        var target = targetObject.AddComponent<TreasureCreature>();
        target.Initialize(game, player.transform, 0f, 0f, 0.1f, 3);
        target.enabled = false;
        SetPrivateField(game, "harpoonUnlocked", true);
        SetPrivateField(game, "harpoonAmmo", 1);
        SetPrivateField(game, "currentHarpoonDamage", 1);

        var walkableField = typeof(TreasureGameV2).GetField("walkable", BindingFlags.Instance | BindingFlags.NonPublic);
        var walkable = (HashSet<Vector2Int>)walkableField.GetValue(game);
        for (int y = -10; y <= 10; y++)
        for (int x = -10; x <= 10; x++)
            walkable.Add(new Vector2Int(x, y));

        var creaturesField = typeof(TreasureGameV2).GetField("creatures", BindingFlags.Instance | BindingFlags.NonPublic);
        var creatures = (List<TreasureCreature>)creaturesField.GetValue(game);
        creatures.Add(target);

        Assert.AreSame(target, game.FindHarpoonTarget(player.transform.position));
        Assert.IsTrue(game.FireHarpoon(Vector2.right));

        yield return new WaitForSeconds(1f);

        Assert.Less(target.Health, 3, "The fired projectile should home in and damage the locked target.");

        Object.Destroy(gameObject);
        Object.Destroy(world);
        Object.Destroy(player);
        Object.Destroy(projectilePrefab);
        Object.Destroy(targetObject);
        Object.Destroy(settings);
        yield return null;
    }

    [UnityTest]
    public IEnumerator AmbushWaveSpawnsAndUpgradeChoicePausesThreats()
    {
        var settings = ScriptableObject.CreateInstance<TreasureCampaignSettings>();
        settings.ambushWaveFirstDelay = 1f;
        settings.ambushWaveInterval = 1f;
        settings.ambushWaveWarningDuration = 0.5f;
        settings.ambushWaveMinimumSpawnDistance = 2f;
        settings.ambushWaveSize = 1;
        settings.maxAmbushWaves = 1;
        settings.creatureSpeed = 5f;
        settings.aggroDistance = 20f;

        var gameObject = new GameObject("Play Mode Tide Test Game");
        var game = gameObject.AddComponent<TreasureGameV2>();
        game.enabled = false;
        SetPrivateField(game, "settings", settings);
        SetPrivateField(game, "result", TreasureRules.Result.Playing);
        SetPrivateField(game, "islandIndex", 0);
        SetPrivateField(game, "activeThreatCount", 0);

        var world = new GameObject("Play Mode Tide Test World");
        var player = new GameObject("Play Mode Tide Test Player");
        SetPrivateField(game, "world", world.transform);
        SetPrivateField(game, "player", player.transform);

        var creaturePrefab = new GameObject("Play Mode Tide Test Creature Prefab");
        creaturePrefab.AddComponent<SpriteRenderer>();
        creaturePrefab.AddComponent<TreasureCreature>();
        settings.creaturePrefab = creaturePrefab;

        var waveCells = (List<Vector2Int>)typeof(TreasureGameV2)
            .GetField("ambushWaveCells", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(game);
        waveCells.Add(new Vector2Int(4, 0));
        waveCells.Add(new Vector2Int(5, 0));

        var updateWaves = typeof(TreasureGameV2).GetMethod("UpdateAmbushWaves", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(updateWaves);
        updateWaves.Invoke(game, new object[] { 1f });
        Assert.AreEqual(0, GetPrivateField<int>(game, "ambushWavesSpawned"));
        Assert.Greater(GetPrivateField<float>(game, "ambushWaveWarningRemaining"), 0f);

        updateWaves.Invoke(game, new object[] { 0.5f });
        Assert.AreEqual(1, GetPrivateField<int>(game, "ambushWavesSpawned"));
        Assert.AreEqual(1, GetPrivateField<int>(game, "activeThreatCount"));
        var creatures = (List<TreasureCreature>)typeof(TreasureGameV2)
            .GetField("creatures", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(game);
        Assert.AreEqual(1, creatures.Count);
        Assert.AreEqual(1, waveCells.Count);

        updateWaves.Invoke(game, new object[] { 5f });
        Assert.AreEqual(1, GetPrivateField<int>(game, "activeThreatCount"), "Wave cap must prevent additional reinforcements.");

        SetPrivateField(game, "awaitingUpgradeChoice", true);
        Vector3 creaturePosition = creatures[0].transform.position;
        yield return new WaitForSeconds(0.15f);
        Assert.Less(Vector3.Distance(creaturePosition, creatures[0].transform.position), 0.001f, "Threats must pause while an upgrade choice is open.");

        Object.Destroy(gameObject);
        Object.Destroy(world);
        Object.Destroy(player);
        Object.Destroy(creaturePrefab);
        Object.Destroy(settings);
        yield return null;
    }

    static T GetPrivateField<T>(object target, string fieldName)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field, "Missing field: " + fieldName);
        return (T)field.GetValue(target);
    }

    static void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field, "Missing field: " + fieldName);
        field.SetValue(target, value);
    }
}