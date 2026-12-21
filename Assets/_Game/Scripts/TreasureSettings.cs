using UnityEngine;

[CreateAssetMenu(menuName = "Treasure/Settings")]
public sealed class TreasureSettings : ScriptableObject
{
    public float moveSpeed = 5f;
    public float digCooldown = 0.65f;
    public float digRange = 1.15f;
    public float timeLimit = 120f;
    public int treasureCount = 3;
    public float hotDistance = 2f;
    public float warmDistance = 5f;
    public float coldDistance = 9f;
    public int width = 25;
    public int height = 15;
    public float playerRadius = 0.27f;
    public GameObject waterPrefab, sandPrefab, grassPrefab, rockPrefab, playerPrefab, treasurePrefab, dugPrefab;
}
