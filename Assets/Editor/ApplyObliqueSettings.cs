using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 把斜裁剪参数写到当前打开的场景里（不会自动保存，你自己按 Ctrl+S）。
/// 菜单：Tools/Portal/Apply Oblique Settings
/// </summary>
public static class ApplyObliqueSettings
{
    [MenuItem("Tools/Portal/Apply Oblique Settings")]
    public static void Run()
    {
        var syncs = Object.FindObjectsOfType<PortalCameraSync>(true);
        Debug.Log("[ApplyOblique] 找到 PortalCameraSync: " + syncs.Length + " 个");

        foreach (var s in syncs)
        {
            Undo.RecordObject(s, "Apply Oblique");
            s.useObliqueClipping = true;
            s.frustumNear = 0.05f;

            if (s.portalCamera != null)
            {
                Undo.RecordObject(s.portalCamera, "Apply Oblique Cam");
                s.portalCamera.nearClipPlane = 0.05f;
                s.portalCamera.farClipPlane = 1000f;
            }

            EditorUtility.SetDirty(s);
            Debug.Log($"[ApplyOblique] {s.name}: oblique={s.useObliqueClipping}, frustumNear={s.frustumNear}");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[ApplyOblique] DONE（请按 Ctrl+S 保存场景）");
    }
}
