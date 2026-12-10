using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 把两块门屏幕的材质换成 Portal/Screen shader，并把 Renderer 引用接到相机脚本上。
/// 菜单：Tools/Portal/Setup Screens
/// </summary>
public static class SetupPortalScreens
{
    [MenuItem("Tools/Portal/Setup Screens")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        var sh = Shader.Find("Portal/Screen");
        if (sh == null) { Debug.LogError("[SetupScreens] 找不到 Portal/Screen shader"); return; }

        SetMat("Assets/Mat_PortalScreen.mat", sh);
        SetMat("Assets/Mat_PortalScreen2.mat", sh);

        var cams = Object.FindObjectsOfType<PortalCameraSync>(true);
        foreach (var c in cams)
        {
            string screenName = c.name == "PortalCamera2" ? "PortalScreen2" : "PortalScreen";
            var go = GameObject.Find(screenName);
            if (go != null)
            {
                c.screen = go.GetComponent<Renderer>();
                EditorUtility.SetDirty(c);
                Debug.Log($"[SetupScreens] {c.name}.screen = {screenName}");
            }
            else Debug.LogWarning("[SetupScreens] 找不到 " + screenName);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/SampleScene.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("[SetupScreens] DONE");
    }

    static void SetMat(string path, Shader sh)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { Debug.LogWarning("[SetupScreens] 缺材质 " + path); return; }
        var tex = m.mainTexture;
        m.shader = sh;
        m.mainTexture = tex;
        EditorUtility.SetDirty(m);
        Debug.Log($"[SetupScreens] {path}: shader={m.shader.name}, tex={tex?.name}");
    }
}
