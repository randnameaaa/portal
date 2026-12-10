using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class BuildReturnPortal
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Tools/Portal/Build Return Portal")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Debug.Log("[BuildReturnPortal] 场景已打开: " + scene.name);

        // ---------------- 找到已有对象 ----------------
        GameObject portalA = Find("PortalA");
        GameObject portalB = Find("PortalB");
        GameObject player = Find("Player");
        GameObject mainCam = Find("Main Camera");
        GameObject portalCam = Find("PortalCamera");
        GameObject portalScreen = Find("PortalScreen");
        GameObject portalTrigger = Find("PortalTrigger");

        if (portalA == null || portalB == null || player == null || mainCam == null ||
            portalCam == null || portalScreen == null || portalTrigger == null)
        {
            Debug.LogError("[BuildReturnPortal] 缺少必要对象，中止");
            return;
        }

        // ---------------- 1. 渲染纹理 ----------------
        string rtPath = "Assets/LookThroughRT2.renderTexture";
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
        if (rt == null)
        {
            rt = new RenderTexture(600, 500, 24, RenderTextureFormat.ARGB32);
            rt.name = "LookThroughRT2";
            AssetDatabase.CreateAsset(rt, rtPath);
            Debug.Log("[BuildReturnPortal] 新建 RT: " + rtPath);
        }
        else
        {
            rt.Release();
            rt.width = 600;
            rt.height = 500;
            rt.depth = 24;
            rt.antiAliasing = 1;
            rt.useMipMap = false;
            rt.filterMode = FilterMode.Bilinear;
            rt.Create();
            EditorUtility.SetDirty(rt);
            Debug.Log("[BuildReturnPortal] 复用 RT: " + rtPath);
        }

        // ---------------- 2. 材质 ----------------
        string matPath = "Assets/Mat_PortalScreen2.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        Shader unlit = Shader.Find("Unlit/Texture");
        if (unlit == null) { Debug.LogError("找不到 Unlit/Texture"); return; }

        if (mat == null)
        {
            mat = new Material(unlit);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.shader = unlit;
        mat.mainTexture = rt;
        EditorUtility.SetDirty(mat);
        Debug.Log("[BuildReturnPortal] 材质: " + matPath);

        // ---------------- 3. 返回用的相机 ----------------
        DestroyIfExists("PortalCamera2");
        var cam2go = Object.Instantiate(portalCam);
        cam2go.name = "PortalCamera2";
        cam2go.transform.SetParent(null);

        var camSrc = portalCam.GetComponent<Camera>();
        var cam2 = cam2go.GetComponent<Camera>();
        if (cam2 == null) cam2 = cam2go.AddComponent<Camera>();
        cam2.clearFlags = camSrc.clearFlags;
        cam2.backgroundColor = camSrc.backgroundColor;
        cam2.cullingMask = camSrc.cullingMask;
        cam2.orthographic = camSrc.orthographic;
        cam2.fieldOfView = camSrc.fieldOfView;
        cam2.nearClipPlane = camSrc.nearClipPlane;
        cam2.farClipPlane = camSrc.farClipPlane;
        cam2.depth = camSrc.depth;
        cam2.allowHDR = camSrc.allowHDR;
        cam2.allowMSAA = camSrc.allowMSAA;
        cam2.targetTexture = rt;

        var listener = cam2go.GetComponent<AudioListener>();
        if (listener != null) Object.DestroyImmediate(listener);

        var sync = cam2go.GetComponent<PortalCameraSync>();
        if (sync == null) sync = cam2go.AddComponent<PortalCameraSync>();
        sync.playerCamera = mainCam.transform;
        sync.portalA = portalB.transform;     // 反向：从 B 进去
        sync.portalB = portalA.transform;     // 从 A 出来
        sync.portalCamera = cam2;
        sync.portalSize = new Vector2(3f, 2.5f);
        EditorUtility.SetDirty(sync);
        Debug.Log("[BuildReturnPortal] 新建 PortalCamera2（A/B 已互换）");

        // ---------------- 4. 返回方向的屏幕 ----------------
        DestroyIfExists("PortalScreen2");
        var screen2 = Object.Instantiate(portalScreen);
        screen2.name = "PortalScreen2";
        screen2.transform.SetParent(null);
        screen2.transform.position = new Vector3(0f, 1.25f, 205.85f);
        screen2.transform.rotation = Quaternion.identity;
        screen2.transform.localScale = new Vector3(3f, 2.5f, 1f);

        var mr2 = screen2.GetComponent<MeshRenderer>();
        if (mr2 == null) mr2 = screen2.AddComponent<MeshRenderer>();
        mr2.sharedMaterial = mat;

        var mc2 = screen2.GetComponent<MeshCollider>();
        if (mc2 != null) Object.DestroyImmediate(mc2);
        Debug.Log("[BuildReturnPortal] 新建 PortalScreen2 @ z=205.85");

        // 正向屏幕也去掉碰撞体，避免挡住玩家
        var mc1 = portalScreen.GetComponent<MeshCollider>();
        if (mc1 != null) Object.DestroyImmediate(mc1);

        // ---------------- 5. 返回方向的触发区 ----------------
        DestroyIfExists("PortalTriggerBack");
        var trig2 = Object.Instantiate(portalTrigger);
        trig2.name = "PortalTriggerBack";
        trig2.transform.SetParent(null);
        trig2.transform.position = new Vector3(0f, 1.25f, 205.9f);
        trig2.transform.rotation = Quaternion.identity;

        var box2 = trig2.GetComponent<BoxCollider>();
        if (box2 == null) box2 = trig2.AddComponent<BoxCollider>();
        box2.isTrigger = true;
        box2.center = Vector3.zero;
        box2.size = new Vector3(3f, 2.5f, 0.6f);

        var pt2 = trig2.GetComponent<PortalTrigger>();
        if (pt2 == null) pt2 = trig2.AddComponent<PortalTrigger>();
        pt2.portalA = portalB.transform;
        pt2.portalB = portalA.transform;
        pt2.player = player.transform;
        pt2.pushOut = 0.5f;
        pt2.cooldown = 0.5f;
        EditorUtility.SetDirty(pt2);

        // 正向触发区也补齐参数
        var pt1 = portalTrigger.GetComponent<PortalTrigger>();
        if (pt1 != null)
        {
            pt1.portalA = portalA.transform;
            pt1.portalB = portalB.transform;
            pt1.player = player.transform;
            pt1.pushOut = 0.5f;
            pt1.cooldown = 0.5f;
            EditorUtility.SetDirty(pt1);
        }
        Debug.Log("[BuildReturnPortal] 新建 PortalTriggerBack @ z=205.9");

        // ---------------- 6. 保存 ----------------
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BuildReturnPortal] DONE 场景已保存");
    }

    static GameObject Find(string name)
    {
        var go = GameObject.Find(name);
        if (go == null) Debug.LogWarning("[BuildReturnPortal] 找不到对象: " + name);
        return go;
    }

    static void DestroyIfExists(string name)
    {
        var go = GameObject.Find(name);
        if (go != null)
        {
            Debug.Log("[BuildReturnPortal] 删除旧的: " + name);
            Object.DestroyImmediate(go);
        }
    }
}
