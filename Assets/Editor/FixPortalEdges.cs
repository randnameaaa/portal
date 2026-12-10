using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 修复门边缘的锯齿缝：
/// Quad 比洞口每边大 2cm，并往墙里缩，
/// 让 Quad 的边界藏进墙体内部，可见边界交给"墙洞边缘"（干净的几何边界）。
/// 菜单：Tools/Portal/Fix Portal Edges
/// </summary>
public static class FixPortalEdges
{
    [MenuItem("Tools/Portal/Fix Portal Edges")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();

        // 门洞 3 x 2.5，每边放大 2cm
        var size = new Vector2(3.04f, 2.54f);
        // 墙厚 0.2（5.8~6.0 与 205.8~206.0）；屏幕放在靠房间那一侧、往里 2cm
        const float zFront = 5.82f;
        const float zBack = 205.82f;

        var syncs = Object.FindObjectsOfType<PortalCameraSync>(true);
        foreach (var s in syncs)
        {
            bool isBack = s.name == "PortalCamera2";
            string quadName = isBack ? "PortalScreen2" : "PortalScreen";
            var quad = GameObject.Find(quadName);
            if (quad == null) { Debug.LogWarning("[FixEdges] 找不到 " + quadName); continue; }

            Undo.RecordObject(s, "Fix Portal Edges");
            Undo.RecordObject(quad.transform, "Fix Portal Edges");

            s.portalSize = size;                      // 视锥同步放大，保证 uv 不越界

            var t = quad.transform;
            t.localScale = new Vector3(size.x, size.y, 1f);
            Vector3 p = t.position;
            t.position = new Vector3(p.x, p.y, isBack ? zBack : zFront);

            EditorUtility.SetDirty(s);
            EditorUtility.SetDirty(quad);
            Debug.Log($"[FixEdges] {quadName}: size={size}, z={t.position.z}");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[FixEdges] 完成，按 Ctrl+S 保存场景");
    }
}
