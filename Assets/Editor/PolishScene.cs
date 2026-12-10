using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 场景美化：环境光、天花板、室内补光、几个箱子（提供深度参照）。
/// 菜单：Tools/Portal/Polish Scene
/// </summary>
public static class PolishScene
{
    [MenuItem("Tools/Portal/Polish Scene")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

        var room1 = GameObject.Find("room");
        var room2 = GameObject.Find("room2");

        // ---------- 环境光 ----------
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.48f, 0.50f, 0.55f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = false;

        Material white = Mat(room1, "floor");
        Material red = Mat(room2, "floor");

        // ---------- 天花板 ----------
        AddBox(room1.transform, "Ceiling", new Vector3(0f, 3.95f, 0f), new Vector3(12f, 0.2f, 12f), white);
        AddBox(room2.transform, "Ceiling", new Vector3(0f, 3.95f, 0f), new Vector3(12f, 0.2f, 12f), red);

        // ---------- 补光 ----------
        AddLight(room1.transform, "RoomLight1", new Vector3(0f, 3.3f, 0f), new Color(1f, 0.97f, 0.92f), 1.6f, 18f);
        AddLight(room2.transform, "RoomLight2", new Vector3(0f, 3.3f, 0f), new Color(1f, 0.95f, 0.90f), 1.6f, 18f);

        // ---------- Room2 里摆点东西，提供深度参照 ----------
        Material crate = GetOrCreateMat("Assets/Mat_Crate.mat", new Color(0.55f, 0.62f, 0.75f));
        Material crate2 = GetOrCreateMat("Assets/Mat_Crate2.mat", new Color(0.85f, 0.78f, 0.55f));

        // room2 原点在 z=200，门在局部 z=+5.9，房间向后延伸到 z=-6
        AddBox(room2.transform, "Crate_A", new Vector3(-1.8f, 0.5f, -1.0f), new Vector3(1f, 1f, 1f), crate);
        AddBox(room2.transform, "Crate_B", new Vector3(-1.8f, 1.5f, -1.0f), new Vector3(0.9f, 0.9f, 0.9f), crate2);
        AddBox(room2.transform, "Pillar",   new Vector3(3.6f, 3.0f, -2.5f), new Vector3(0.8f, 6f, 0.8f), red);
        AddBox(room2.transform, "Crate_C", new Vector3(1.9f, 0.5f, -2.5f), new Vector3(1f, 1f, 1f), crate2);
        AddBox(room2.transform, "Crate_D", new Vector3(0.6f, 0.35f, -4.2f), new Vector3(0.7f, 0.7f, 0.7f), crate);

        // Room1 也放一个，方便对照
        AddBox(room1.transform, "Crate_1", new Vector3(3.5f, 0.5f, 2.0f), new Vector3(1f, 1f, 1f), crate);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/SampleScene.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("[PolishScene] DONE");
    }

    static Material Mat(GameObject room, string child)
    {
        var t = room.transform.Find(child);
        if (t == null) return null;
        var r = t.GetComponent<MeshRenderer>();
        return r != null ? r.sharedMaterial : null;
    }

    static Material GetOrCreateMat(string path, Color c)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var existing = parent.Find(name);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var r = go.GetComponent<MeshRenderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
    }

    static void AddLight(Transform parent, string name, Vector3 pos, Color c, float intensity, float range)
    {
        var existing = parent.Find(name);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }
}

