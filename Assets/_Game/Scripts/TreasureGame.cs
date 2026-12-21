using System.Collections.Generic;
using UnityEngine;

public sealed class TreasureGame : MonoBehaviour
{
    [SerializeField] TreasureSettings settings;
    public TreasureSettings Settings => settings;
    public bool IsPlaying => result == TreasureRules.Result.Playing;
    readonly HashSet<Vector2Int> walkable = new HashSet<Vector2Int>();
    readonly List<Vector2Int> treasures = new List<Vector2Int>();
    readonly List<Vector2Int> found = new List<Vector2Int>();
    Transform world;
    Transform player;
    TreasureRules.Result result;
    float remaining, cooldown, heat;
    int seconds;
    string timerText, countText, hint;
    Color heatColor;
    GUIStyle label, heading, centered;

    void Start() { Build(); }

    bool Land(int x, int y)
    {
        float dx = (x + 0.5f - settings.width * 0.5f) / (settings.width * 0.46f);
        float dy = (y + 0.5f - settings.height * 0.5f) / (settings.height * 0.46f);
        return dx * dx + dy * dy <= 1f;
    }

    GameObject Tile(GameObject prefab, Vector2Int cell)
    {
        return Instantiate(prefab, new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0), Quaternion.identity, world);
    }

    void Build()
    {
        world = new GameObject("Island runtime").transform;
        walkable.Clear(); found.Clear(); treasures.Clear();
        var candidates = new List<Vector2Int>();
        var center = new Vector2Int(settings.width / 2, settings.height / 2);
        for (int y = 0; y < settings.height; y++)
        for (int x = 0; x < settings.width; x++)
        {
            var cell = new Vector2Int(x, y);
            bool land = Land(x, y);
            bool rock = land && x % 5 == 2 && y % 4 == 1 && cell != center;
            bool grass = land && ((x * 17 + y * 13) % 11 < 2);
            Tile(!land ? settings.waterPrefab : rock ? settings.rockPrefab : grass ? settings.grassPrefab : settings.sandPrefab, cell);
            if (land && !rock)
            {
                walkable.Add(cell);
                if (cell != center) candidates.Add(cell);
            }
        }
        treasures.AddRange(TreasureRules.Place(candidates, settings.treasureCount, new System.Random()));
        var avatar = Instantiate(settings.playerPrefab, new Vector3(center.x + 0.5f, center.y + 0.5f, -1), Quaternion.identity, world);
        player = avatar.transform;
        avatar.SendMessage("BindGame", this, SendMessageOptions.RequireReceiver);
        remaining = settings.timeLimit; cooldown = 0; result = TreasureRules.Result.Playing;
        countText = null;
        seconds = -1;
        UpdateDisplay();
    }

    public void Restart()
    {
        if (world != null) { world.gameObject.SetActive(false); Destroy(world.gameObject); }
        Build();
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
        if (delta.sqrMagnitude == 0) return;
        Vector2 p = player.position;
        Vector2 next = p + new Vector2(delta.x, 0);
        if (Fits(next)) p = next;
        next = p + new Vector2(0, delta.y);
        if (Fits(next)) p = next;
        player.position = new Vector3(p.x, p.y, -1);
    }

    public void Dig()
    {
        if (!IsPlaying || cooldown > 0) return;
        cooldown = settings.digCooldown;
        Tile(settings.dugPrefab, Vector2Int.FloorToInt(player.position)).transform.position += new Vector3(0, 0, -0.3f);
        for (int i = 0; i < treasures.Count; i++)
        {
            var cell = treasures[i];
            if (found.Contains(cell)) continue;
            Vector2 p = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
            if ((p - (Vector2)player.position).sqrMagnitude > settings.digRange * settings.digRange) continue;
            found.Add(cell);
            var chest = Tile(settings.treasurePrefab, cell);
            chest.transform.position += new Vector3(0, 0, -0.7f);
        }
        result = TreasureRules.Evaluate(found.Count, treasures.Count, remaining);
        countText = "TREASURE  " + found.Count + " / " + treasures.Count;
    }

    void Update()
    {
        if (player == null || !IsPlaying) return;
        remaining = Mathf.Max(0, remaining - Time.deltaTime);
        cooldown = Mathf.Max(0, cooldown - Time.deltaTime);
        result = TreasureRules.Evaluate(found.Count, treasures.Count, remaining);
        UpdateDisplay();
    }

    void UpdateDisplay()
    {
        int s = Mathf.CeilToInt(remaining);
        if (s != seconds) { seconds = s; timerText = "TIME  " + (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }
        if (countText == null) countText = "TREASURE  0 / " + treasures.Count;
        float dist = float.PositiveInfinity;
        for (int i = 0; i < treasures.Count; i++)
        {
            var c = treasures[i];
            if (found.Contains(c)) continue;
            dist = Mathf.Min(dist, Vector2.Distance(player.position, new Vector2(c.x + 0.5f, c.y + 0.5f)));
        }
        heat = TreasureRules.Heat(dist, settings.coldDistance);
        if (dist <= settings.hotDistance) { hint = "HOT"; heatColor = new Color(1f, 0.35f, 0.19f); }
        else if (dist <= settings.warmDistance) { hint = "WARM"; heatColor = new Color(1f, 0.7f, 0.22f); }
        else { hint = "COLD"; heatColor = new Color(0.24f, 0.75f, 0.94f); }
    }

    void Box(Rect r, Color c)
    {
        Color old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old;
    }

    void OnGUI()
    {
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 25, normal = { textColor = Color.white } };
            heading = new GUIStyle(label) { fontSize = 34, fontStyle = FontStyle.Bold };
            centered = new GUIStyle(heading) { alignment = TextAnchor.MiddleCenter };
        }
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1));
        Color panel = new Color(0.12f, 0.19f, 0.19f, 0.96f);
        Box(new Rect(24, 20, 1872, 74), panel);
        GUI.Label(new Rect(48, 32, 500, 50), "ISLAND TREASURE", heading);
        GUI.Label(new Rect(650, 38, 350, 45), countText ?? "", label);
        GUI.Label(new Rect(1050, 38, 300, 45), timerText ?? "", label);
        GUI.Label(new Rect(1400, 38, 170, 45), hint ?? "", label);
        Box(new Rect(1570, 49, 280, 18), new Color(0.24f, 0.31f, 0.32f));
        Box(new Rect(1570, 49, 280 * heat, 18), heatColor);
        Box(new Rect(24, 1006, 1872, 52), panel);
        GUI.Label(new Rect(48, 1010, 1300, 44), "WASD  MOVE     SPACE  DIG     R  RESTART", label);
        if (!IsPlaying)
        {
            Box(new Rect(0, 0, 1920, 1080), new Color(0.05f, 0.1f, 0.12f, 0.6f));
            Box(new Rect(610, 350, 700, 340), panel);
            GUI.Label(new Rect(610, 390, 700, 70), result == TreasureRules.Result.Won ? "TREASURE FOUND!" : "TIME IS UP", centered);
            GUI.Label(new Rect(610, 500, 700, 70), "Press R to play again", centered);
        }
        GUI.matrix = old;
    }
}
