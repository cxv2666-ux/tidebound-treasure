using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;


public sealed class TreasureExpansionTests
{
    [TestCase(5, 5, 0, 4, 1f, TreasureRules.Result.Won)]
    [TestCase(5, 5, 1, 4, 1f, TreasureRules.Result.Playing)]
    [TestCase(4, 5, 0, 4, 1f, TreasureRules.Result.Playing)]
    [TestCase(5, 5, 0, 0, 1f, TreasureRules.Result.Lost)]
    [TestCase(5, 5, 0, 4, 0f, TreasureRules.Result.Lost)]
    public void ExpeditionRequiresTreasureGoalAndThreatsCleared(int found, int total, int creatures, int hearts, float time, TreasureRules.Result expected)
    {
        Assert.AreEqual(expected, TreasureRules.Evaluate(found, total, creatures, hearts, time));
    }

    [Test]
    public void TreasureAndCreatureSpawnsStayOnWalkableUnoccupiedCells()
    {
        var walkable = new List<Vector2Int>();
        for (int y = 0; y < 12; y++)
        for (int x = 0; x < 18; x++)
            if ((x + y) % 5 != 0) walkable.Add(new Vector2Int(x, y));
        var rng = new System.Random(41);
        var treasures = TreasureRules.Place(walkable, 5, rng);
        var excluded = new HashSet<Vector2Int>(treasures);
        var enemyCells = new List<Vector2Int>();
        foreach (var cell in walkable) if (!excluded.Contains(cell)) enemyCells.Add(cell);
        var enemies = TreasureRules.Place(enemyCells, 8, rng);
        foreach (var cell in treasures) Assert.Contains(cell, walkable);
        foreach (var cell in enemies)
        {
            Assert.Contains(cell, walkable);
            Assert.IsFalse(excluded.Contains(cell));
        }
    }

[Test]
public void RandomLootCanRollAllThreeUpgradesAndHarpoon()
{
    var seen = new HashSet<TreasureRules.Loot>();
    for (int seed = 0; seed < 100; seed++)
        seen.Add(TreasureRules.RollLoot(new System.Random(seed)));
    Assert.AreEqual(4, seen.Count);
    Assert.IsTrue(seen.Contains(TreasureRules.Loot.PearlHarpoon));
}


[Test]
public void SpacedTreasurePlacementFallsBackToUniqueCellsOnCrowdedIslands()
{
    var cells = new List<Vector2Int> { Vector2Int.zero, Vector2Int.right, Vector2Int.right * 2 };
    var treasures = TreasureRules.PlaceSpaced(cells, 3, 5f, new System.Random(11));
    Assert.AreEqual(3, treasures.Count);
    Assert.AreEqual(3, new HashSet<Vector2Int>(treasures).Count);
    foreach (var cell in treasures) Assert.Contains(cell, cells);
}


[Test]
public void SpacedTreasurePlacementKeepsSevenUniqueCellsApartWhenRoomAllows()
{
    var walkable = new List<Vector2Int>();
    for (int y = 0; y < 24; y++)
    for (int x = 0; x < 32; x++)
        walkable.Add(new Vector2Int(x, y));
    var treasures = TreasureRules.PlaceSpaced(walkable, 7, 5f, new System.Random(73));
    Assert.AreEqual(7, treasures.Count);
    Assert.AreEqual(7, new HashSet<Vector2Int>(treasures).Count);
    foreach (var cell in treasures) Assert.Contains(cell, walkable);
    for (int i = 0; i < treasures.Count; i++)
    for (int j = i + 1; j < treasures.Count; j++)
        Assert.GreaterOrEqual(Vector2.Distance(treasures[i], treasures[j]), 5f);
}


[Test]
public void GoalAllowsLeavingBonusChestsBehind()
{
    Assert.AreEqual(TreasureRules.Result.Won, TreasureRules.Evaluate(3, 3, 0, 4, 120f));
    Assert.AreEqual(TreasureRules.Result.Playing, TreasureRules.Evaluate(2, 3, 0, 4, 120f));
}


[Test]
public void HarpoonAutoAimPrefersLowestHealthThenNearest()
{
    Assert.IsTrue(TreasureRules.IsBetterAimTarget(1, 16f, 2, 4f));
    Assert.IsTrue(TreasureRules.IsBetterAimTarget(2, 1f, 2, 4f));
    Assert.IsFalse(TreasureRules.IsBetterAimTarget(2, 9f, 2, 4f));
    Assert.IsFalse(TreasureRules.IsBetterAimTarget(3, 1f, 2, 4f));
}





[Test]
public void FiredAutoAimHarpoonPassesLockedTargetToProjectile()
{
    var settings = ScriptableObject.CreateInstance<TreasureCampaignSettings>();
    settings.harpoonRange = 8f;
    settings.harpoonProjectileSpeed = 3f;
    settings.harpoonGuidanceTurnSpeed = 720f;
    settings.harpoonHitRadius = 0.4f;
    settings.harpoonCooldown = 1f;

    var gameObject = new GameObject("Harpoon Integration Test Game");
    var game = gameObject.AddComponent<TreasureGameV2>();
    game.enabled = false;
    SetPrivateField(game, "settings", settings);
    SetPrivateField(game, "result", TreasureRules.Result.Playing);

    var world = new GameObject("Harpoon Integration Test World");
    var player = new GameObject("Harpoon Integration Test Player");
    SetPrivateField(game, "world", world.transform);
    SetPrivateField(game, "player", player.transform);

    var projectilePrefab = new GameObject("Harpoon Integration Test Projectile");
    projectilePrefab.AddComponent<TreasureProjectile>();
    settings.harpoonProjectilePrefab = projectilePrefab;

    var targetObject = new GameObject("Harpoon Integration Test Target");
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
    Assert.AreEqual(0, game.HarpoonAmmo);

    TreasureProjectile firedProjectile = world.transform.GetChild(0).GetComponent<TreasureProjectile>();
    var lockedTargetField = typeof(TreasureProjectile).GetField("lockedTarget", BindingFlags.Instance | BindingFlags.NonPublic);
    Assert.NotNull(lockedTargetField);
    Assert.AreSame(target, lockedTargetField.GetValue(firedProjectile));

    UnityEngine.Object.DestroyImmediate(gameObject);
    UnityEngine.Object.DestroyImmediate(world);
    UnityEngine.Object.DestroyImmediate(player);
    UnityEngine.Object.DestroyImmediate(projectilePrefab);
    UnityEngine.Object.DestroyImmediate(targetObject);
    UnityEngine.Object.DestroyImmediate(settings);
}

static void SetPrivateField(object target, string fieldName, object value)
{
    var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
    Assert.NotNull(field, "Missing field: " + fieldName);
    field.SetValue(target, value);
}

[Test]
public void HarpoonGuidanceTurnsTowardTargetAtConfiguredRate()
{
    Vector2 steered = TreasureRules.SteerDirection(Vector2.right, Vector2.up, 30f);
    Assert.AreEqual(30f, Vector2.SignedAngle(Vector2.right, steered), 0.01f);

    Vector2 reached = TreasureRules.SteerDirection(steered, Vector2.up, 90f);
    Assert.AreEqual(90f, Vector2.SignedAngle(Vector2.right, reached), 0.01f);
}

[Test]
public void HarpoonGuidanceKeepsHeadingWhenTargetIsGone()
{
    Vector2 current = new Vector2(1f, 1f).normalized;
    Vector2 result = TreasureRules.SteerDirection(current, Vector2.zero, 45f);
    Assert.AreEqual(current.x, result.x, 0.0001f);
    Assert.AreEqual(current.y, result.y, 0.0001f);
}

[Test]
public void ThreatGoalAllowsOptionalEnemiesButKeepsBossMandatory()
{
    Assert.AreEqual(0, TreasureRules.RequiredThreatsRemaining(4, 4, false, false));
    Assert.AreEqual(2, TreasureRules.RequiredThreatsRemaining(3, 5, false, false));
    Assert.AreEqual(1, TreasureRules.RequiredThreatsRemaining(8, 8, true, true));
    Assert.AreEqual(0, TreasureRules.RequiredThreatsRemaining(8, 8, true, false));
}
}
