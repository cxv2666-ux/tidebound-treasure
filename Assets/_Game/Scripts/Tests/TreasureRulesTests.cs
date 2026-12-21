using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public sealed class TreasureRulesTests
{
    [Test]
    public void PlacementUsesUniqueAllowedCells()
    {
        var cells = new List<Vector2Int>();
        for (int x = 0; x < 8; x++) cells.Add(new Vector2Int(x, 1));
        cells.Add(cells[0]);
        for (int seed = 0; seed < 100; seed++)
        {
            var placed = TreasureRules.Place(cells, 3, new System.Random(seed));
            Assert.AreEqual(3, new HashSet<Vector2Int>(placed).Count);
            foreach (var cell in placed) Assert.Contains(cell, cells);
        }
    }

    [Test]
    public void PlacementRejectsInsufficientUniqueCells()
    {
        var cells = new[] { Vector2Int.zero, Vector2Int.zero };
        Assert.Throws<ArgumentOutOfRangeException>(() => TreasureRules.Place(cells, 2, new System.Random(1)));
    }

    [TestCase(0, 3, 10f, TreasureRules.Result.Playing)]
    [TestCase(2, 3, 1f, TreasureRules.Result.Playing)]
    [TestCase(3, 3, 0.01f, TreasureRules.Result.Won)]
    [TestCase(2, 3, 0f, TreasureRules.Result.Lost)]
    [TestCase(3, 3, 0f, TreasureRules.Result.Lost)]
    public void EvaluatesTimeAndTreasureCount(int found, int total, float time, TreasureRules.Result expected)
    {
        Assert.AreEqual(expected, TreasureRules.Evaluate(found, total, time));
    }

    [Test]
    public void HeatIncreasesAsDistanceDecreases()
    {
        Assert.AreEqual(0f, TreasureRules.Heat(10f, 9f));
        Assert.Greater(TreasureRules.Heat(2f, 9f), TreasureRules.Heat(5f, 9f));
        Assert.AreEqual(1f, TreasureRules.Heat(0f, 9f));
    }
    [TestCase(41f, 0, false)]
    [TestCase(42f, 0, true)]
    [TestCase(99.9f, 1, false)]
    [TestCase(100f, 1, true)]
    [TestCase(100f, 2, false)]
    public void AmbushWavesTriggerOnScheduleAndStopAtCap(float elapsed, int wavesSpawned, bool expected)
    {
        Assert.AreEqual(expected, TreasureRules.IsAmbushWaveDue(elapsed, wavesSpawned, 2, 42f, 58f));
    }

}
