using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 门框收尾：
/// 1) 打开 MSAA 4x（消除门洞边缘锯齿）
/// 2) 把带门洞的那三块墙板从 20cm 削薄到 5cm（斜看时门套不会那么宽）
/// 菜单：Tools/Portal/Refine Doorway
/// </summary>
public static class RefineDoorway
{
    [MenuItem("Tools/Portal/Refine Doorway")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);

        // ---- 1. 抗锯齿 ----
        QualitySettings.antiAliasing = 4;
        Debug.Log($"[Refine] 当前质量等级 AA = {QualitySettings.antiAliasing}");

        // ---- 2. 削薄门洞所在的墙板 ----
        int changed = 0;
        foreach (var roomName in new[] { "room", "room2" })
        {
            var room = GameObject.Find(roomName);
            if (room == null) continue;

            foreach (var childName in new[] { "wallS_1", "wallS_2", "wallS_3" })
            {
                var t = room.transform.Find(childName);
                if (t == null) continue;

                Undo.RecordObject(t, "Refine Doorway");
                var s = t.localScale;
                s.z = 0.05f;                       // 20cm -> 5cm
                t.localScale = s;

                var p = t.localPosition;
                p.z = 5.825f;                      // 保持房间侧表面仍在 5.8
                t.localPosition = p;

                EditorUtility.SetDirty(t);
                changed++;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/SampleScene.unity");
        AssetDatabase.SaveAssets();
        Debug.Log($"[Refine] 墙板处理 {changed} 块，场景已保存");
    }
}
