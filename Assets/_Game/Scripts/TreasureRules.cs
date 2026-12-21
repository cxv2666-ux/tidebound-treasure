using System;
using System.Collections.Generic;
using UnityEngine;

public static class TreasureRules
{
    public enum Result { Playing, Won, Lost }
    public enum Loot { CoconutTonic, PearlSpade, TideCompass, PearlHarpoon }

    public static List<Vector2Int> Place(IReadOnlyList<Vector2Int> cells, int count, System.Random random)
    {
        var pool = new List<Vector2Int>(new HashSet<Vector2Int>(cells));
        if (count < 0 || count > pool.Count) throw new ArgumentOutOfRangeException(nameof(count));
        for (int i = 0; i < count; i++)
        {
            int j = random.Next(i, pool.Count);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }
        return pool.GetRange(0, count);
    }

public static List<Vector2Int> PlaceSpaced(IReadOnlyList<Vector2Int> cells, int count, float minimumDistance, System.Random random)
{
    if (random == null) throw new ArgumentNullException(nameof(random));
    var pool = new List<Vector2Int>(new HashSet<Vector2Int>(cells));
    if (count < 0 || count > pool.Count) throw new ArgumentOutOfRangeException(nameof(count));
    for (int i = pool.Count - 1; i > 0; i--)
    {
        int j = random.Next(i + 1);
        Vector2Int swap = pool[i];
        pool[i] = pool[j];
        pool[j] = swap;
    }
    var result = new List<Vector2Int>(count);
    float minimumSquared = minimumDistance * minimumDistance;
    for (int i = 0; i < pool.Count && result.Count < count; i++)
    {
        bool farEnough = true;
        for (int j = 0; j < result.Count; j++)
        {
            if (((Vector2)(pool[i] - result[j])).sqrMagnitude < minimumSquared)
            {
                farEnough = false;
                break;
            }
        }
        if (farEnough) result.Add(pool[i]);
    }
    if (result.Count < count)
    {
        for (int i = 0; i < pool.Count && result.Count < count; i++)
            if (!result.Contains(pool[i])) result.Add(pool[i]);
    }
    return result;
}


    public static Result Evaluate(int found, int total, float remaining)
    {
        if (remaining <= 0f) return Result.Lost;
        return found >= total ? Result.Won : Result.Playing;
    }

    public static Loot RollLoot(System.Random random)
    {
        return (Loot)random.Next(0, 4);
    }

    public static Result Evaluate(int found, int total, int creaturesRemaining, int hearts, float remaining)
    {
        if (remaining <= 0f || hearts <= 0) return Result.Lost;
        return found >= total && creaturesRemaining == 0 ? Result.Won : Result.Playing;
    }

    public static float Heat(float distance, float coldDistance)
    {
        return coldDistance > 0f ? Mathf.Clamp01(1f - distance / coldDistance) : 0f;
    }


public static bool IsBetterAimTarget(int candidateHealth, float candidateDistanceSquared, int bestHealth, float bestDistanceSquared)
{
    return candidateHealth < bestHealth ||
           (candidateHealth == bestHealth && candidateDistanceSquared < bestDistanceSquared);
}


public static Vector2 SteerDirection(Vector2 currentDirection, Vector2 targetDirection, float maxDegrees)
{
    if (targetDirection.sqrMagnitude <= 0.0001f)
        return currentDirection.sqrMagnitude > 0.0001f ? currentDirection.normalized : Vector2.right;
    if (currentDirection.sqrMagnitude <= 0.0001f)
        return targetDirection.normalized;

    float currentAngle = Mathf.Atan2(currentDirection.y, currentDirection.x) * Mathf.Rad2Deg;
    float targetAngle = Mathf.Atan2(targetDirection.y, targetDirection.x) * Mathf.Rad2Deg;
    float nextAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, Mathf.Max(0f, maxDegrees));
    float radians = nextAngle * Mathf.Deg2Rad;
    return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
}

public static int RequiredThreatsRemaining(int defeated, int requiredGoal, bool bossRequired, bool bossAlive)
{
    int remaining = Mathf.Max(0, requiredGoal - defeated);
    if (bossRequired && bossAlive) remaining = Mathf.Max(1, remaining);
    return remaining;
}


public static bool IsAmbushWaveDue(float elapsedIslandSeconds, int wavesSpawned, int maxWaves, float firstDelay, float interval)
{
    if (maxWaves <= 0 || wavesSpawned < 0 || wavesSpawned >= maxWaves) return false;
    float dueTime = Mathf.Max(0f, firstDelay) + wavesSpawned * Mathf.Max(0f, interval);
    return elapsedIslandSeconds >= dueTime;
}
}
