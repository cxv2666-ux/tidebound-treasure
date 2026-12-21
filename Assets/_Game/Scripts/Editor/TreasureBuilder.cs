using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TreasureBuilder
{
    const string Root = "Assets/_Game/";

    [MenuItem("Treasure/Build Island Scene")]
    public static void Build()
    {
        string[] names = { "Water", "Sand", "Grass", "Rock", "Explorer", "Chest", "Dug" };
        foreach (string n in names)
            if (File.Exists(Root + "Art/" + n + ".png") || File.Exists(Root + "Prefabs/" + n + ".prefab"))
                throw new System.Exception("Asset already exists: " + n);
        if (File.Exists(Root + "Data/IslandSettings.asset") || File.Exists(Root + "Scenes/Island.unity"))
            throw new System.Exception("Island assets already exist.");
        var prefabs = new GameObject[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            string art = Root + "Art/" + names[i] + ".png";
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++) tex.SetPixel(x, y, Pixel(i, x, y));
            tex.Apply();
            File.WriteAllBytes(art, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(art, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(art);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var go = new GameObject(names[i]);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(art);
            sr.sortingOrder = i == 4 ? 5 : i == 5 ? 4 : i == 6 ? 3 : i == 3 ? 2 : 0;
            if (i == 4) go.AddComponent<TreasurePlayer>();
            prefabs[i] = PrefabUtility.SaveAsPrefabAsset(go, Root + "Prefabs/" + names[i] + ".prefab");
            Object.DestroyImmediate(go);
        }
        var settings = ScriptableObject.CreateInstance<TreasureSettings>();
        settings.waterPrefab = prefabs[0]; settings.sandPrefab = prefabs[1]; settings.grassPrefab = prefabs[2];
        settings.rockPrefab = prefabs[3]; settings.playerPrefab = prefabs[4];
        settings.treasurePrefab = prefabs[5]; settings.dugPrefab = prefabs[6];
        AssetDatabase.CreateAsset(settings, Root + "Data/IslandSettings.asset");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SceneManager.SetActiveScene(scene);
        var camera = new GameObject("Island Camera").AddComponent<Camera>();
        camera.tag = "MainCamera"; camera.orthographic = true; camera.orthographicSize = 9.2f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(34, 81, 91, 255);
        camera.transform.position = new Vector3(settings.width * 0.5f, settings.height * 0.5f, -10);
        var game = new GameObject("Island Game").AddComponent<TreasureGame>();
        var so = new SerializedObject(game);
        so.FindProperty("settings").objectReferenceValue = settings;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, Root + "Scenes/Island.unity");
        AssetDatabase.SaveAssets();
    }

    static Color32 Pixel(int kind, int x, int y)
    {
        int noise = (x * 13 + y * 7 + x * y * 3) % 29;
        if (kind == 0) return (y % 7 == 2 && x % 9 < 5) ? C(74,151,158) : noise < 4 ? C(51,123,137) : C(46,112,128);
        if (kind == 1) return noise < 3 ? C(200,158,91) : noise > 25 ? C(240,207,141) : C(224,185,117);
        if (kind == 2) return noise < 5 ? C(89,126,66) : C(133,157,80);
        if (kind == 3)
        {
            if (x < 2 || x > 13 || y < 2 || y > 13) return C(0,0,0,0);
            return y > 10 ? C(135,130,105) : x < 5 ? C(100,98,83) : C(112,110,94);
        }
        if (kind == 4)
        {
            string[] rows = {
                ".....HHHHHH.....", "....HBBBBBBH....", "...HBBBBBBBBH...", "..HBBBBBBBBBBH..",
                ".HHHHHHHHHHHHHH.", "...HSSSSSSSSH...", "...HSDS S DSH...", "...HSSSSSSSSH...",
                "....HSSSSSSH....", "....HCCCC CCH...", "...HGGCCCCGGH...", "..HSGGGGGGGGSH..",
                "..HSGGGGGGGGSH..", "...HHBBBBBBHH...", "....HBBHHBBH....", "....HHH..HHH...."
            };
            char ch = rows[15-y][x];
            return ch == 'H' ? C(71,49,33) : ch == 'B' ? C(185,133,65) : ch == 'S' ? C(241,181,123) :
                   ch == 'D' ? C(57,43,30) : ch == 'C' ? C(51,127,140) : ch == 'G' ? C(106,139,67) : C(0,0,0,0);
        }
        if (kind == 5)
        {
            if (x < 2 || x > 13 || y < 3 || y > 12) return C(0,0,0,0);
            if (x == 7 || x == 8 || y == 8) return C(244,190,69);
            return y > 8 ? C(166,91,45) : C(115,66,36);
        }
        float dx = x - 7.5f, dy = y - 7.5f;
        return dx*dx + dy*dy < 35 ? C(143,101,55) : C(0,0,0,0);
    }

    static Color32 C(byte r, byte g, byte b, byte a = 255) { return new Color32(r,g,b,a); }
}
