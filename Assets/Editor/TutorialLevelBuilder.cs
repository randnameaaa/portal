using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 新手指引关卡生成器（第 1 关：走廊 + 地板/天花板传送门）。
///
/// 用法：
///   菜单 Portal Game / 重建新手指引关卡
///   或命令行 Unity -batchmode -executeMethod TutorialLevelBuilder.Build
///
/// 生成结果：Assets/Scenes/Level01_Tutorial.unity
/// </summary>
public partial class TutorialLevelBuilder
{
    const string ScenePath = "Assets/Scenes/Level01_Tutorial.unity";
    const string MatDir = "Assets/Level/Materials";
    const string LevelDir = "Assets/Level";
    const string QuadPath = "Assets/Level/PortalQuad.asset";
    const string RtToRoom = "Assets/Level/RT_Portal_ToRoom.renderTexture";
    const string RtToChamber = "Assets/Level/RT_Portal_ToChamber.renderTexture";
    const string RtToButton = "Assets/Level/RT_Portal_ToButton.renderTexture";
    const string RtToPlayer = "Assets/Level/RT_Portal_ToPlayer.renderTexture";
    const string RtL2Shaft = "Assets/Level/RT_L2_Shaft.renderTexture";
    const string RtL2Ceil = "Assets/Level/RT_L2_Ceiling.renderTexture";
    const string RtL2Launch = "Assets/Level/RT_L2_Launch.renderTexture";
    const string RtL2Pad = "Assets/Level/RT_L2_Pad.renderTexture";

    // 传送门尺寸（米）
    static readonly Vector2 PortalSize = new Vector2(2.4f, 2.4f);
    // 第一关（第二对门）：墙上的矮缝 2.4 宽 x 1.3 高
    static readonly Vector2 PortalSize2 = new Vector2(2.4f, 1.3f);
    static readonly Vector2 SlotPos2 = new Vector2(20.5f, 0f);      // (x, y)，z=24：地板上的门
    static readonly float SlotZ = 24f;
    static readonly Vector2 CeilPos2 = new Vector2(25f, 5.98f);      // (x, y)，z=24

    // 地板洞中心 / 天花板洞中心
    static readonly Vector3 PortalAPos = new Vector3(0f, 0f, 23f);
    static readonly Vector3 PortalBPos = new Vector3(7.5f, 5.98f, 23f);

    // ---- 第二关：34 米高的竖井 ----
    static readonly Vector3 L2A1 = new Vector3(30f, 0f, 6f);      // 青色：地板门
    static readonly Vector3 L2B1 = new Vector3(30f, 34f, 6f);     // 青色：天花板门
    static readonly Vector3 L2A2 = new Vector3(34f, 0f, 6f);      // 琥珀：地板门（A1 东侧 1.6m 实地之外）
    static readonly Vector3 L2B2 = new Vector3(38f, 0f, 6f);      // 琥珀：地板门（发射口）
    const float L2CeilY = 34f;
    const float L2LedgeY = 22f;                                   // 出口台高度
    static readonly Vector3 L2Ledge = new Vector3(44.2f, 21.8f, 6f);

    static Material matWall, matFloor, matChamberFloor, matRoomBFloor, matStep,
                    matAccent, matRim, matGlass, matExitFrame, matExitPanel, matScreenA, matScreenB;
    static Material matLevelFloor, matCrate, matPlateIdle, matPlateActive,
                    matGateFrame, matGatePanel, matGateGlow, matScreenC, matScreenD;
    static Material matLevel2Floor, matLevel2Wall, matL2Ledge, matRimCyan, matRimAmber,
                    matScreenL2A, matScreenL2B, matScreenL2C, matScreenL2D;
    static Mesh quadMesh;

    // =============================================================
    [MenuItem("Portal Game/重建新手指引关卡")]
    public static void BuildMenu()
    {
        if (EditorUtility.DisplayDialog("重建关卡", "会重新生成 Level01_Tutorial.unity，已有的手工改动会丢失。继续？", "继续", "取消"))
            Build();
    }

    /// <summary>批处理入口：构建完成后主动退出编辑器（不能配 -quit，否则会在脚本重载阶段就退出）。</summary>
    public static void BuildBatch()
    {
        try
        {
            Build();
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[TutorialLevelBuilder] 构建失败：" + e);
            EditorApplication.Exit(1);
        }
    }

    /// <summary>构建主流程。</summary>
    public static void Build()
    {
        PrepareAssets();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.27f, 0.30f, 0.36f);
        RenderSettings.skybox = null;
        RenderSettings.fog = false;

        var root = new GameObject("Level").transform;

        BuildCorridor(root);
        BuildChamber(root);
        BuildRoomB(root);
        var mainCamera = BuildPlayer(root);
        BuildPortals(root, mainCamera);
        BuildLevelOne(root, mainCamera);
        BuildLevelTwo(root, mainCamera);
        BuildLevelThree(root, mainCamera);   // 第 3 关：四秒半（代码在 TutorialLevelBuilder.Level3.cs）
        BuildLevelFour(root, mainCamera);    // 第 4 关：借光（代码在 TutorialLevelBuilder.Level4.cs）
        BuildLights(root);
        BuildHudAndZones(root);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[TutorialLevelBuilder] 关卡已生成：" + ScenePath);
    }

    // =============================================================
    // 资源
    // =============================================================
    static void PrepareAssets()
    {
        if (!AssetDatabase.IsValidFolder(LevelDir)) AssetDatabase.CreateFolder("Assets", "Level");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(LevelDir, "Materials");

        matWall = Mat("Mat_Wall", new Color(0.52f, 0.55f, 0.60f), 0.18f);
        matFloor = Mat("Mat_Floor", new Color(0.30f, 0.32f, 0.36f), 0.22f);
        matChamberFloor = Mat("Mat_ChamberFloor", new Color(0.26f, 0.29f, 0.34f), 0.35f);
        matRoomBFloor = Mat("Mat_RoomBFloor", new Color(0.36f, 0.34f, 0.30f), 0.20f);
        matStep = Mat("Mat_Step", new Color(0.72f, 0.46f, 0.22f), 0.10f);
        matAccent = Mat("Mat_Accent", new Color(0.14f, 0.16f, 0.19f), 0.45f, 0.3f);
        matRim = EmissiveMat("Mat_PortalRim", new Color(0.10f, 0.12f, 0.14f),
                             new Color(0.15f, 0.85f, 1f), 2.2f);
        matGlass = GlassMat("Mat_Glass");
        matExitFrame = EmissiveMat("Mat_ExitFrame", new Color(0.10f, 0.14f, 0.10f),
                                   new Color(0.25f, 1f, 0.45f), 2f);
        matExitPanel = Mat("Mat_ExitPanel", new Color(0.06f, 0.07f, 0.08f), 0.15f);

        // ---- 第一关 ----
        matLevelFloor = Mat("Mat_Level1Floor", new Color(0.31f, 0.33f, 0.31f), 0.25f);
        matCrate = Mat("Mat_Crate", new Color(0.80f, 0.55f, 0.22f), 0.18f);
        matPlateIdle = EmissiveMat("Mat_Plate_Idle", new Color(0.22f, 0.06f, 0.05f),
                                   new Color(1f, 0.18f, 0.12f), 2.0f);
        matPlateActive = EmissiveMat("Mat_Plate_Active", new Color(0.12f, 0.24f, 0.15f),
                                     new Color(0.20f, 1f, 0.45f), 3.0f);
        matGateFrame = EmissiveMat("Mat_GateFrame", new Color(0.10f, 0.15f, 0.11f),
                                   new Color(0.25f, 1f, 0.45f), 1.8f);
        matGatePanel = Mat("Mat_GatePanel", new Color(0.06f, 0.08f, 0.07f), 0.2f);
        matGateGlow = EmissiveMat("Mat_GateGlow", new Color(0.30f, 0.75f, 0.45f),
                                  new Color(0.45f, 1f, 0.60f), 3.2f);

        // ---- 第二关 ----
        matLevel2Floor = Mat("Mat_Level2Floor", new Color(0.26f, 0.28f, 0.33f), 0.22f);
        matLevel2Wall = Mat("Mat_Level2Wall", new Color(0.30f, 0.33f, 0.40f), 0.16f);
        matL2Ledge = Mat("Mat_L2Ledge", new Color(0.36f, 0.32f, 0.26f), 0.30f);
        matRimCyan = UnlitMat("Mat_Rim_Cyan", new Color(0.16f, 0.86f, 1f));
        matRimAmber = UnlitMat("Mat_Rim_Amber", new Color(1f, 0.58f, 0.16f));

        quadMesh = BuildQuadMesh();

        var rtA = MakeRT(RtToRoom, "RT_Portal_ToRoom");
        var rtB = MakeRT(RtToChamber, "RT_Portal_ToChamber");
        var rtC = MakeRT(RtToButton, "RT_Portal_ToButton");
        var rtD = MakeRT(RtToPlayer, "RT_Portal_ToPlayer");

        matScreenA = ScreenMat("Mat_PortalScreen_A", rtA);
        matScreenB = ScreenMat("Mat_PortalScreen_B", rtB);
        matScreenC = ScreenMat("Mat_PortalScreen_C", rtC);
        matScreenD = ScreenMat("Mat_PortalScreen_D", rtD);

        // ---- 第二关的门：青色一对，琥珀色一对 ----
        var rtL2Shaft = MakeRT(RtL2Shaft, "RT_L2_Shaft");
        var rtL2Ceil = MakeRT(RtL2Ceil, "RT_L2_Ceiling");
        var rtL2Launch = MakeRT(RtL2Launch, "RT_L2_Launch");
        var rtL2Pad = MakeRT(RtL2Pad, "RT_L2_Pad");

        matScreenL2A = ScreenMat("Mat_PortalScreen_L2A", rtL2Shaft, new Color(0.72f, 0.92f, 1f), 0.10f);
        matScreenL2B = ScreenMat("Mat_PortalScreen_L2B", rtL2Ceil, new Color(0.72f, 0.92f, 1f), 0.10f);
        matScreenL2C = ScreenMat("Mat_PortalScreen_L2C", rtL2Launch, new Color(1f, 0.86f, 0.72f), 0.10f);
        matScreenL2D = ScreenMat("Mat_PortalScreen_L2D", rtL2Pad, new Color(1f, 0.86f, 0.72f), 0.10f);

        // ---- 第 3 关的材质与门后贴图（放在 Level3 那个 partial 里） ----
        PrepareLevelThreeAssets();

        // ---- 第 4 关的材质、发光材质与门后贴图 ----
        PrepareLevelFourAssets();
    }

    static Material Mat(string name, Color c, float smoothness = 0.1f, float metallic = 0f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.name = name;
        m.SetColor("_Color", c);
        m.SetFloat("_Glossiness", smoothness);
        m.SetFloat("_Metallic", metallic);
        string path = MatDir + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material EmissiveMat(string name, Color baseColor, Color emission, float intensity)
    {
        var m = Mat(name, baseColor, 0.35f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission * intensity);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>不受光照影响的纯色材质，用来做"发光"标识条。</summary>
    static Material UnlitMat(string name, Color c)
    {
        var shader = Shader.Find("Unlit/Color");
        var m = new Material(shader);
        m.name = name;
        m.SetColor("_Color", c);
        string path = MatDir + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material GlassMat(string name)
    {
        var shader = Shader.Find("Portal/Glass");
        if (shader == null)
        {
            Debug.LogError("[TutorialLevelBuilder] 找不到 Portal/Glass shader");
            shader = Shader.Find("Standard");
        }
        var m = new Material(shader);
        m.name = name;

        if (shader.name == "Portal/Glass")
        {
            m.SetColor("_Color", new Color(0.42f, 0.66f, 0.80f, 0.10f));
            m.SetColor("_RimColor", new Color(0.65f, 0.92f, 1f, 0.55f));
            m.SetFloat("_RimPower", 3.2f);
        }
        else
        {
            m.SetColor("_Color", new Color(0.55f, 0.82f, 0.95f, 0.13f));
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3000;
        }

        string path = MatDir + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material ScreenMat(string name, RenderTexture rt, Color? tint = null, float glow = 0f)
    {
        var shader = Shader.Find("Portal/Screen");
        if (shader == null) Debug.LogError("[TutorialLevelBuilder] 找不到 Portal/Screen shader");
        var m = new Material(shader);
        m.name = name;
        m.SetTexture("_MainTex", rt);
        m.SetColor("_Tint", tint.HasValue ? tint.Value : Color.white);
        m.SetFloat("_Glow", glow);
        string path = MatDir + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static RenderTexture MakeRT(string path, string name)
    {
        var rt = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32);
        rt.name = name;
        rt.antiAliasing = 1;
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(rt, path);
        return rt;
    }

    /// <summary>朝 +Z 的 1x1 面片，法线 +Z，用来当传送门屏幕（Unity 自带 Quad 法线朝 -Z，会背对玩家）。</summary>
    static Mesh BuildQuadMesh()
    {
        var mesh = new Mesh();
        mesh.name = "PortalQuad";
        mesh.SetVertices(new List<Vector3>
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f)
        });
        mesh.SetUVs(0, new List<Vector2>
        {
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
        });
        mesh.SetNormals(new List<Vector3>
        {
            Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward
        });
        // 绕序必须让正面（+Z 一侧）朝外，否则 Cull Back 会把屏幕从玩家这侧剔掉
        mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
        mesh.RecalculateBounds();

        AssetDatabase.DeleteAsset(QuadPath);
        AssetDatabase.CreateAsset(mesh, QuadPath);
        return mesh;
    }

    // =============================================================
    // 走廊：x[-2,2]，z[-2,18]，顶 4m
    // =============================================================
    static void BuildCorridor(Transform root)
    {
        var g = new GameObject("Corridor").transform;
        g.SetParent(root, false);

        // 地板整条铺到底（不再留缺口）
        Box(g, "Floor", new Vector3(0f, -0.1f, 7.9f), new Vector3(4.4f, 0.2f, 20.2f), matFloor);

        Box(g, "Wall_W", new Vector3(-2.1f, 2f, 7.9f), new Vector3(0.2f, 4f, 20.2f), matWall);
        Box(g, "Wall_E", new Vector3(2.1f, 2f, 7.9f), new Vector3(0.2f, 4f, 20.2f), matWall);
        Box(g, "Wall_Start", new Vector3(0f, 2f, -2.1f), new Vector3(4.4f, 4f, 0.2f), matWall);
        Box(g, "Ceiling", new Vector3(0f, 4.1f, 7.9f), new Vector3(4.4f, 0.2f, 20.2f), matWall);

        // 教学用台阶（0.6m）与高台（1.0m）
        Box(g, "Step_06", new Vector3(0f, 0.3f, 7f), new Vector3(4f, 0.6f, 2f), matStep);
        Box(g, "Ledge_10", new Vector3(0f, 0.5f, 16.25f), new Vector3(4f, 1.0f, 2.5f), matStep);

        // 出口方向的地面箭头（两段窄条，简单当指引）
        Box(g, "Arrow_1", new Vector3(0f, 0.011f, 1.4f), new Vector3(0.12f, 0.02f, 0.8f), matRim);
        Box(g, "Arrow_2", new Vector3(0f, 0.011f, 2.2f), new Vector3(0.12f, 0.02f, 0.8f), matRim);
    }

    // =============================================================
    // 门厅：x[-3,3]，z[18,26]，顶 6m，地板上开 2.4x2.4 的洞
    // =============================================================
    static void BuildChamber(Transform root)
    {
        var g = new GameObject("Chamber").transform;
        g.SetParent(root, false);

        // 洞：x[-1.2,1.2]，z[21.8,24.2]
        // 地面整体压低 1 毫米、并与走廊地板重叠 0.1m：避免两块板顶面共面产生 z-fighting
        Box(g, "Floor_S", new Vector3(0f, -0.101f, 19.85f), new Vector3(6.4f, 0.2f, 3.9f), matChamberFloor);
        Box(g, "Floor_N", new Vector3(0f, -0.101f, 25.1f), new Vector3(6.4f, 0.2f, 1.8f), matChamberFloor);
        Box(g, "Floor_W", new Vector3(-2.1f, -0.101f, 23f), new Vector3(1.8f, 0.2f, 2.4f), matChamberFloor);
        Box(g, "Floor_E", new Vector3(2.1f, -0.101f, 23f), new Vector3(1.8f, 0.2f, 2.4f), matChamberFloor);

        Box(g, "Wall_N", new Vector3(0f, 3f, 26.1f), new Vector3(6.4f, 6f, 0.2f), matWall);
        Box(g, "Wall_W", new Vector3(-3.1f, 3f, 22f), new Vector3(0.2f, 6f, 8.4f), matWall);
        Box(g, "Ceiling", new Vector3(0f, 6.1f, 22f), new Vector3(6.4f, 0.2f, 8.4f), matWall);

        // 东墙：z 18~20 是实墙，z 20~26 是透明墙（和隔壁房间共用）
        Box(g, "Wall_E_Solid", new Vector3(3.1f, 3f, 19f), new Vector3(0.2f, 6f, 2.2f), matWall);

        // 玻璃做成“单面片 + 隐形碰撞盒”：
        // 单面片只有一个图元，掠射角下不会前后两片抢深度，也就不会闪；
        // 尺寸故意伸进地板和天花板里，避免和它们的边线共面留缝。
        var glassGo = new GameObject("Wall_E_Glass");
        glassGo.transform.SetParent(g, false);
        glassGo.transform.position = new Vector3(3.06f, 3f, 23f);
        glassGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);   // 法线朝向门厅
        glassGo.transform.localScale = new Vector3(6.1f, 6.1f, 1f);
        glassGo.AddComponent<MeshFilter>().sharedMesh = quadMesh;
        var gr = glassGo.AddComponent<MeshRenderer>();
        gr.sharedMaterial = matGlass;
        gr.shadowCastingMode = ShadowCastingMode.Off;
        gr.receiveShadows = false;

        var glassCol = new GameObject("Wall_E_GlassCollider");
        glassCol.transform.SetParent(g, false);
        glassCol.transform.position = new Vector3(3.06f, 3f, 23f);
        glassCol.AddComponent<BoxCollider>().size = new Vector3(0.3f, 6f, 6f);

        // z=18 的进门框（开口 4x4）
        Box(g, "Door_L", new Vector3(-2.5f, 3f, 18.1f), new Vector3(1f, 6f, 0.2f), matWall);
        Box(g, "Door_R", new Vector3(2.5f, 3f, 18.1f), new Vector3(1f, 6f, 0.2f), matWall);
        Box(g, "Door_Top", new Vector3(0f, 5f, 18.1f), new Vector3(4f, 2f, 0.2f), matWall);

        // 地板洞的发光边框（告诉玩家这里不是陷阱，是门）
        Box(g, "Rim_X1", new Vector3(-1.26f, 0.011f, 23f), new Vector3(0.1f, 0.022f, 2.64f), matRim);
        Box(g, "Rim_X2", new Vector3(1.26f, 0.011f, 23f), new Vector3(0.1f, 0.022f, 2.64f), matRim);
        Box(g, "Rim_Z1", new Vector3(0f, 0.011f, 21.74f), new Vector3(2.64f, 0.022f, 0.1f), matRim);
        Box(g, "Rim_Z2", new Vector3(0f, 0.011f, 24.26f), new Vector3(2.64f, 0.022f, 0.1f), matRim);
    }

    // =============================================================
    // 隔壁房间：x[3,15]，z[18,30]，顶 6m，天花板开洞
    // =============================================================
    static void BuildRoomB(Transform root)
    {
        var g = new GameObject("RoomB").transform;
        g.SetParent(root, false);

        Box(g, "Floor", new Vector3(9f, -0.1f, 24f), new Vector3(12.4f, 0.2f, 12.4f), matRoomBFloor);
        Box(g, "Wall_N", new Vector3(9f, 3f, 30.1f), new Vector3(12.4f, 6f, 0.2f), matWall);
        Box(g, "Wall_S", new Vector3(9f, 3f, 17.9f), new Vector3(12.4f, 6f, 0.2f), matWall);
        // 东墙：z 23.15~24.85 是通往第一关的门洞（高 2.7m），其余是实墙
        Box(g, "Wall_E_S", new Vector3(15.1f, 3f, 20.575f), new Vector3(0.2f, 6f, 5.15f), matWall);
        Box(g, "Wall_E_N", new Vector3(15.1f, 3f, 27.425f), new Vector3(0.2f, 6f, 5.15f), matWall);
        Box(g, "Wall_E_Top", new Vector3(15.1f, 4.35f, 24f), new Vector3(0.2f, 3.3f, 1.7f), matWall);

        // 西墙（与门厅共用）：z 26~30 是实墙，z 18~20 实墙，中间是玻璃（已在门厅里建）
        Box(g, "Wall_W_N", new Vector3(3.1f, 3f, 28.1f), new Vector3(0.2f, 6f, 4.2f), matWall);

        // 天花板开洞：x[6.3,8.7]，z[21.8,24.2]
        Box(g, "Ceil_S", new Vector3(9f, 6.1f, 19.9f), new Vector3(12.4f, 0.2f, 3.8f), matWall);
        Box(g, "Ceil_N", new Vector3(9f, 6.1f, 27.1f), new Vector3(12.4f, 0.2f, 5.8f), matWall);
        Box(g, "Ceil_W", new Vector3(4.65f, 6.1f, 23f), new Vector3(3.4f, 0.2f, 2.4f), matWall);
        Box(g, "Ceil_E", new Vector3(11.85f, 6.1f, 23f), new Vector3(6.3f, 0.2f, 2.4f), matWall);

        // 天花板洞的发光边框（从下往上看得见）
        Box(g, "Rim_X1", new Vector3(6.16f, 5.985f, 23f), new Vector3(0.1f, 0.022f, 2.64f), matRim);
        Box(g, "Rim_X2", new Vector3(8.84f, 5.985f, 23f), new Vector3(0.1f, 0.022f, 2.64f), matRim);
        Box(g, "Rim_Z1", new Vector3(7.5f, 5.985f, 21.74f), new Vector3(2.64f, 0.022f, 0.1f), matRim);
        Box(g, "Rim_Z2", new Vector3(7.5f, 5.985f, 24.26f), new Vector3(2.64f, 0.022f, 0.1f), matRim);

        // 出口：通往第一关的门洞（不挡人的发光门框）
        Box(g, "ExitFrame_L", new Vector3(15.06f, 1.35f, 23.15f), new Vector3(0.12f, 2.7f, 0.1f), matExitFrame, false);
        Box(g, "ExitFrame_R", new Vector3(15.06f, 1.35f, 24.85f), new Vector3(0.12f, 2.7f, 0.1f), matExitFrame, false);
        Box(g, "ExitFrame_T", new Vector3(15.06f, 2.72f, 24f), new Vector3(0.12f, 0.1f, 1.7f), matExitFrame, false);
        Box(g, "ExitThresh", new Vector3(15.06f, 0.03f, 24f), new Vector3(0.12f, 0.06f, 1.7f), matExitFrame, false);

        // 落点附近两三个箱子，给个参照物，也方便看清自己从多高掉下来
        BoxCrate(g, "Crate_A", new Vector3(5.2f, 0.5f, 27.2f), 1f);
        BoxCrate(g, "Crate_B", new Vector3(12.4f, 0.35f, 20.4f), 0.7f);
    }

    static void BoxCrate(Transform parent, string name, Vector3 center, float size)
    {
        var go = Box(parent, name, center, new Vector3(size, size, size), matStep);
        go.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
    }

    // =============================================================
    // 玩家 + 相机
    // =============================================================
    static Camera BuildPlayer(Transform root)
    {
        var go = new GameObject("Player");
        go.tag = "Player";
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(0f, 0.1f, -1f);

        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;
        cc.slopeLimit = 45f;
        cc.skinWidth = 0.08f;

        var pivot = new GameObject("CameraPivot");
        pivot.transform.SetParent(go.transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(pivot.transform, false);
        camGo.transform.localPosition = Vector3.zero;
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.12f;
        cam.farClipPlane = 600f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
        camGo.AddComponent<AudioListener>();

        var pc = go.AddComponent<PlayerController>();
        pc.cameraPivot = pivot.transform;
        pc.respawnPosition = go.transform.position;

        var carry = go.AddComponent<PlayerCarry>();
        carry.cameraTransform = camGo.transform;

        return cam;
    }

    // =============================================================
    // 传送门：地板 A（朝上）→ 天花板 B（朝下）
    // =============================================================
    static void BuildPortals(Transform root, Camera mainCamera)
    {
        var g = new GameObject("Portals").transform;
        g.SetParent(root, false);

        // A：地板上的门，法向朝上
        var a = new GameObject("PortalA_Floor");
        a.transform.SetParent(g, false);
        a.transform.position = PortalAPos;
        a.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        // B：天花板上的门，法向朝下
        var b = new GameObject("PortalB_Ceiling");
        b.transform.SetParent(g, false);
        b.transform.position = PortalBPos;
        b.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        // 两块屏幕（朝门法向的 +Z 面）
        var screenA = PortalScreen(a.transform, "PortalScreen_A", matScreenA);
        var screenB = PortalScreen(b.transform, "PortalScreen_B", matScreenB);

        // 看进地板门 → 用 B 侧的虚拟相机
        var rtToRoom = AssetDatabase.LoadAssetAtPath<RenderTexture>(RtToRoom);
        var camToRoom = PortalCamera(g, "PortalCamera_ToRoom", rtToRoom);
        var syncA = camToRoom.gameObject.AddComponent<PortalCameraSync>();
        syncA.playerCamera = mainCamera.transform;
        syncA.portalA = a.transform;
        syncA.portalB = b.transform;
        syncA.portalCamera = camToRoom;
        syncA.portalSize = PortalSize;
        syncA.screen = screenA.GetComponent<Renderer>();

        // 看进天花板门 → 用 A 侧的虚拟相机（从天花板往下看回门厅）
        var rtToChamber = AssetDatabase.LoadAssetAtPath<RenderTexture>(RtToChamber);
        var camToChamber = PortalCamera(g, "PortalCamera_ToChamber", rtToChamber);
        var syncB = camToChamber.gameObject.AddComponent<PortalCameraSync>();
        syncB.playerCamera = mainCamera.transform;
        syncB.portalA = b.transform;
        syncB.portalB = a.transform;
        syncB.portalCamera = camToChamber;
        syncB.portalSize = PortalSize;
        syncB.screen = screenB.GetComponent<Renderer>();

        // 穿越逻辑：眼睛跨过 A 的门面就搬过去
        var tp = new GameObject("PortalTeleport");
        tp.transform.SetParent(g, false);
        var t = tp.AddComponent<PortalTeleport>();
        t.portalA = a.transform;
        t.portalB = b.transform;
        t.portalSize = PortalSize;
        t.eye = mainCamera.transform;
        t.player = mainCamera.GetComponentInParent<PlayerController>();
        t.exitOffset = 0.4f;
        t.cooldown = 0.3f;
    }

    // =============================================================
    // 第一关：按钮房（从 RoomB 的绿色出口门进来）
    //
    //   房间范围 x[15.2, 31.2]，z[18, 30]，顶 6m
    //   玩家区   x[15.2, 23]
    //   按钮区   x[23.2, 31.2]
    //   中间一整面透明墙隔开，只在墙底留一道 2.4m 宽、1.3m 高的矮缝
    //   矮缝 = 传送门 A2（竖着，朝玩家）；按钮区天花板上的洞 = 传送门 B2（朝下）
    //   B2 正下方就是按钮盘：箱子从矮缝进去，从天花板掉出来砸中按钮，人就做不到
    // =============================================================
    static void BuildLevelOne(Transform root, Camera mainCamera)
    {
        var g = new GameObject("RoomC").transform;
        g.SetParent(root, false);

        // ---------- 地板：x[19.3,21.7] × z[23.35,24.65] 留给地板上的传送门 A2 ----------
        Box(g, "Floor_S", new Vector3(23.2f, -0.101f, 20.675f), new Vector3(16.1f, 0.2f, 5.35f), matLevelFloor);
        Box(g, "Floor_N", new Vector3(23.2f, -0.101f, 27.325f), new Vector3(16.1f, 0.2f, 5.3f), matLevelFloor);
        Box(g, "Floor_W", new Vector3(17.225f, -0.101f, 24f), new Vector3(4.15f, 0.2f, 1.3f), matLevelFloor);
        Box(g, "Floor_E", new Vector3(26.475f, -0.101f, 24f), new Vector3(9.55f, 0.2f, 1.3f), matLevelFloor);
        Box(g, "Wall_N", new Vector3(23.2f, 3f, 30.1f), new Vector3(16.1f, 6f, 0.2f), matWall);
        // 南墙：x[18,20] 留出出口门洞（高 3m）
        Box(g, "Wall_S_W", new Vector3(16.575f, 3f, 17.9f), new Vector3(2.85f, 6f, 0.2f), matWall);
        Box(g, "Wall_S_E", new Vector3(25.625f, 3f, 17.9f), new Vector3(11.25f, 6f, 0.2f), matWall);
        Box(g, "Wall_S_Top", new Vector3(19f, 4.5f, 17.9f), new Vector3(2f, 3f, 0.2f), matWall);
        Box(g, "Wall_E", new Vector3(31.15f, 3f, 24f), new Vector3(0.2f, 6f, 12.4f), matWall);

        // ---------- 天花板：x[23.8,26.2] × z[23.35,24.65] 留给 B2 ----------
        Box(g, "Ceil_W", new Vector3(19.5f, 6.1f, 24f), new Vector3(8.6f, 0.2f, 12.4f), matWall);
        Box(g, "Ceil_E", new Vector3(28.7f, 6.1f, 24f), new Vector3(5.0f, 0.2f, 12.4f), matWall);
        Box(g, "Ceil_S", new Vector3(25f, 6.1f, 20.675f), new Vector3(2.4f, 0.2f, 5.35f), matWall);
        Box(g, "Ceil_N", new Vector3(25f, 6.1f, 27.325f), new Vector3(2.4f, 0.2f, 5.3f), matWall);

        // 天花板洞的发光边框
        Box(g, "Rim_X1", new Vector3(23.72f, 5.985f, 24f), new Vector3(0.1f, 0.022f, 2.74f), matRim);
        Box(g, "Rim_X2", new Vector3(26.28f, 5.985f, 24f), new Vector3(0.1f, 0.022f, 2.74f), matRim);
        Box(g, "Rim_Z1", new Vector3(25f, 5.985f, 23.29f), new Vector3(2.64f, 0.022f, 0.1f), matRim);
        Box(g, "Rim_Z2", new Vector3(25f, 5.985f, 24.71f), new Vector3(2.64f, 0.022f, 0.1f), matRim);

        // ---------- 透明墙：一整面，人过不去（唯一的通路是地板上的传送门） ----------
        GlassPiece(g, "Glass_Wall", new Vector3(23.06f, 3f, 24f), new Vector3(12f, 6f, 1f), new Vector3(0f, -90f, 0f));

        // 地板洞的发光边框（告诉玩家这里是门，不是陷阱）
        Box(g, "HoleRim_X1", new Vector3(19.24f, 0.011f, 24f), new Vector3(0.1f, 0.022f, 1.44f), matRim);
        Box(g, "HoleRim_X2", new Vector3(21.76f, 0.011f, 24f), new Vector3(0.1f, 0.022f, 1.44f), matRim);
        Box(g, "HoleRim_Z1", new Vector3(20.5f, 0.011f, 23.29f), new Vector3(2.64f, 0.022f, 0.1f), matRim);
        Box(g, "HoleRim_Z2", new Vector3(20.5f, 0.011f, 24.71f), new Vector3(2.64f, 0.022f, 0.1f), matRim);

        // ---------- 按钮盘 ----------
        var btn = new GameObject("Button");
        btn.transform.SetParent(g, false);
        btn.transform.position = new Vector3(25f, 0f, 24f);

        var plate = Box(btn.transform, "Plate", new Vector3(25f, 0.06f, 24f),
                        new Vector3(2.2f, 0.12f, 2.2f), matPlateIdle);
        Box(btn.transform, "PlateBase", new Vector3(25f, 0.025f, 24f),
            new Vector3(2.5f, 0.05f, 2.5f), matAccent, false);

        var btnCol = btn.AddComponent<BoxCollider>();
        btnCol.isTrigger = true;
        btnCol.center = new Vector3(0f, 0.5f, 0f);
        btnCol.size = new Vector3(2.2f, 0.9f, 2.2f);

        var bp = btn.AddComponent<ButtonPlate>();
        bp.plate = plate.transform;
        bp.plateRenderer = plate.GetComponent<MeshRenderer>();
        bp.idleMaterial = matPlateIdle;
        bp.activeMaterial = matPlateActive;
        bp.pressedMessage = "机关点亮 —— 第一关完成！\n箱子穿过传送门，从天花板砸中了按钮。";

        // ---------- 出口（玩家区南墙）：门框 + 会收进地板里的门板 + 背后的绿光 ----------
        Box(g, "GateFrame_T", new Vector3(19f, 3.0f, 18.08f), new Vector3(2.12f, 0.12f, 0.12f), matGateFrame, false);
        Box(g, "GateFrame_L", new Vector3(18.0f, 1.5f, 18.08f), new Vector3(0.12f, 3.0f, 0.12f), matGateFrame, false);
        Box(g, "GateFrame_R", new Vector3(20.0f, 1.5f, 18.08f), new Vector3(0.12f, 3.0f, 0.12f), matGateFrame, false);

        var gatePanel = Box(g, "GatePanel", new Vector3(19f, 1.5f, 18.03f), new Vector3(1.94f, 2.9f, 0.08f), matGatePanel);
        bp.gatePanel = gatePanel.transform;
        bp.gateSlide = -3.0f;

        // 门洞上沿一道绿光条（只是标识，不能挡住门口 —— 门后就是第二关的房间）
        Box(g, "GateGlow", new Vector3(19f, 2.94f, 17.96f), new Vector3(1.86f, 0.05f, 0.03f), matGateGlow, false);

        var gateLight = new GameObject("GateLight");
        gateLight.transform.SetParent(g, false);
        gateLight.transform.position = new Vector3(19f, 2.4f, 18.8f);
        var gl = gateLight.AddComponent<Light>();
        gl.type = LightType.Point;
        gl.color = new Color(0.35f, 1f, 0.55f);
        gl.intensity = 0f;
        gl.range = 8f;
        gl.shadows = LightShadows.None;
        bp.indicator = gl;

        // ---------- 可搬运的箱子 ----------
        var crate = Box(g, "Crate_Throw", new Vector3(17.8f, 0.3f, 22.4f),
                        new Vector3(0.55f, 0.55f, 0.55f), matCrate);
        var rb = crate.AddComponent<Rigidbody>();
        rb.mass = 4f;
        rb.drag = 1.2f;
        rb.angularDrag = 1.2f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.None;

        var carry = crate.AddComponent<Carryable>();
        carry.body = rb;

        // ---------- 第二对传送门：地板（朝上） → 按钮区天花板（朝下） ----------
        var a2 = new GameObject("PortalA2_Floor");
        a2.transform.SetParent(g, false);
        a2.transform.position = new Vector3(SlotPos2.x, SlotPos2.y, SlotZ);
        a2.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);    // 法线朝上

        var b2 = new GameObject("PortalB2_Ceiling");
        b2.transform.SetParent(g, false);
        b2.transform.position = new Vector3(CeilPos2.x, CeilPos2.y, SlotZ);
        b2.transform.rotation = Quaternion.Euler(90f, 0f, 0f);     // 法线朝下

        var screenC = PortalScreen(a2.transform, "PortalScreen_C", matScreenC, PortalSize2);
        var screenD = PortalScreen(b2.transform, "PortalScreen_D", matScreenD, PortalSize2);

        var rtToButton = AssetDatabase.LoadAssetAtPath<RenderTexture>(RtToButton);
        var camToButton = PortalCamera(g, "PortalCamera_ToButton", rtToButton);
        var syncC = camToButton.gameObject.AddComponent<PortalCameraSync>();
        syncC.playerCamera = mainCamera.transform;
        syncC.portalA = a2.transform;
        syncC.portalB = b2.transform;
        syncC.portalCamera = camToButton;
        syncC.portalSize = PortalSize2;
        syncC.screen = screenC.GetComponent<Renderer>();

        var rtToPlayer = AssetDatabase.LoadAssetAtPath<RenderTexture>(RtToPlayer);
        var camToPlayer = PortalCamera(g, "PortalCamera_ToPlayer", rtToPlayer);
        var syncD = camToPlayer.gameObject.AddComponent<PortalCameraSync>();
        syncD.playerCamera = mainCamera.transform;
        syncD.portalA = b2.transform;
        syncD.portalB = a2.transform;
        syncD.portalCamera = camToPlayer;
        syncD.portalSize = PortalSize2;
        syncD.screen = screenD.GetComponent<Renderer>();

        // 箱子穿门
        var pot = crate.AddComponent<PortalObjectTeleport>();
        pot.body = rb;
        pot.portalA = a2.transform;
        pot.portalB = b2.transform;
        pot.portalSize = PortalSize2;
        pot.exitOffset = 0.3f;

        // ---------- 玩家自己也能掉进去：从按钮区天花板出来 ----------
        var tp2 = new GameObject("PortalTeleport_LevelOne");
        tp2.transform.SetParent(g, false);
        var t2 = tp2.AddComponent<PortalTeleport>();
        t2.portalA = a2.transform;
        t2.portalB = b2.transform;
        t2.portalSize = PortalSize2;
        t2.eye = mainCamera.transform;
        t2.player = mainCamera.GetComponentInParent<PlayerController>();
        t2.exitOffset = 0.4f;
        t2.cooldown = 0.3f;

        // ---------- 掉进按钮区后的提示（不自动送回，按 R 回第一关开头） ----------
        var prison = new GameObject("PenaltyZone");
        prison.transform.SetParent(g, false);
        prison.transform.position = new Vector3(27.2f, 3f, 24f);
        var pcol = prison.AddComponent<BoxCollider>();
        pcol.isTrigger = true;
        pcol.size = new Vector3(7.8f, 6f, 12f);

        var pz = prison.AddComponent<PenaltyZone>();
        pz.message = "你其实并不用进来 —— 按 R 回到第一关开头";

        // ---------- 光 ----------
        PointLight(root, "RoomCLight_W", new Vector3(18.5f, 3.4f, 24f), new Color(1f, 0.92f, 0.80f), 1.8f, 18f);
        PointLight(root, "RoomCLight_E", new Vector3(26.5f, 3.6f, 24f), new Color(0.80f, 0.95f, 1f), 2.0f, 20f);
        PointLight(root, "RoomCLight_N", new Vector3(26f, 3.2f, 27.5f), new Color(0.85f, 0.92f, 1f), 1.2f, 14f);
        PointLight(root, "ButtonLight", new Vector3(25f, 1.6f, 24f), new Color(1f, 0.55f, 0.35f), 1.3f, 10f);

        // ---------- 地面指引箭头 ----------
        Box(g, "Arrow_1", new Vector3(17.5f, 0.011f, 24f), new Vector3(0.8f, 0.02f, 0.12f), matRim);
        Box(g, "Arrow_2", new Vector3(18.4f, 0.011f, 24f), new Vector3(0.8f, 0.02f, 0.12f), matRim);
    }

    // =============================================================
    // 第二关：垂直发射竖井
    //
    //   房间 x[16,46]，z[-6,18]，高 34m，从第一关的绿色出口门直接走进来
    //
    //   第一对门（青色）A1 地板 (30,0,6) → B1 天花板 (30,34,6)
    //       掉进去 → 从天花板原速落下 → 无限下坠、越来越快（终端 -35）
    //   第二对门（琥珀）A2 地板 (34,0,6) → B2 地板 (38,0,6)
    //       和 A1 隔 1.6m 实地，空中横移进去 → 从 B2 垂直弹起约 30m
    //   出口：y=22 的台子 + 东墙 x=46 上的门洞（y[22,25.5]，z[4,8]）
    //       弹出后在顶点附近往右飘，落到台子上走进门洞
    //   B2 → A2 反向也接着，所以掉回发射口会从 A2 再弹一次
    // =============================================================
    static void BuildLevelTwo(Transform root, Camera mainCamera)
    {
        var g = new GameObject("RoomD").transform;
        g.SetParent(root, false);

        // ---------- 地板：三个 2.4×2.4 的洞，A1 / A2 之间留 1.6m 实地 ----------
        Box(g, "Floor_W", new Vector3(22.4f, -0.1f, 6f), new Vector3(12.8f, 0.2f, 24f), matLevel2Floor);
        Box(g, "Floor_M1", new Vector3(32f, -0.1f, 6f), new Vector3(1.6f, 0.2f, 24f), matLevel2Floor);
        Box(g, "Floor_M2", new Vector3(36f, -0.1f, 6f), new Vector3(1.6f, 0.2f, 24f), matLevel2Floor);
        Box(g, "Floor_E", new Vector3(42.6f, -0.1f, 6f), new Vector3(6.8f, 0.2f, 24f), matLevel2Floor);
        Box(g, "Floor_AN", new Vector3(30f, -0.1f, 12.6f), new Vector3(2.4f, 0.2f, 10.8f), matLevel2Floor);
        Box(g, "Floor_AS", new Vector3(30f, -0.1f, -0.6f), new Vector3(2.4f, 0.2f, 10.8f), matLevel2Floor);
        Box(g, "Floor_A2N", new Vector3(34f, -0.1f, 12.6f), new Vector3(2.4f, 0.2f, 10.8f), matLevel2Floor);
        Box(g, "Floor_A2S", new Vector3(34f, -0.1f, -0.6f), new Vector3(2.4f, 0.2f, 10.8f), matLevel2Floor);
        Box(g, "Floor_BN", new Vector3(38f, -0.1f, 12.6f), new Vector3(2.4f, 0.2f, 10.8f), matLevel2Floor);
        Box(g, "Floor_BS", new Vector3(38f, -0.1f, -0.6f), new Vector3(2.4f, 0.2f, 10.8f), matLevel2Floor);

        // ---------- 天花板：只给 B1 留洞 ----------
        Box(g, "Ceil_W", new Vector3(22.4f, L2CeilY + 0.1f, 6f), new Vector3(12.8f, 0.2f, 24f), matLevel2Wall);
        Box(g, "Ceil_E", new Vector3(38.6f, L2CeilY + 0.1f, 6f), new Vector3(14.8f, 0.2f, 24f), matLevel2Wall);
        Box(g, "Ceil_N", new Vector3(30f, L2CeilY + 0.1f, 12.6f), new Vector3(2.4f, 0.2f, 10.8f), matLevel2Wall);
        Box(g, "Ceil_S", new Vector3(30f, L2CeilY + 0.1f, -0.6f), new Vector3(2.4f, 0.2f, 10.8f), matLevel2Wall);

        // ---------- 墙 ----------
        // 北墙：x[16,31.2] 的 6m 以下已经是第一关的南墙，只补上半截
        Box(g, "Wall_N_low", new Vector3(38.6f, 3f, 18.1f), new Vector3(14.8f, 6f, 0.2f), matLevel2Wall);
        Box(g, "Wall_N_up", new Vector3(31f, 20f, 18.1f), new Vector3(30f, 28f, 0.2f), matLevel2Wall);
        Box(g, "Wall_S", new Vector3(31f, 17f, -6.1f), new Vector3(30f, 34f, 0.2f), matLevel2Wall);
        Box(g, "Wall_W", new Vector3(15.9f, 17f, 6f), new Vector3(0.2f, 34f, 24f), matLevel2Wall);

        // 东墙：出口门洞 y[22,25.5]，z[4,8]
        Box(g, "Wall_E_low", new Vector3(46.1f, 11f, 6f), new Vector3(0.2f, 22f, 24f), matLevel2Wall);
        Box(g, "Wall_E_top", new Vector3(46.1f, 29.75f, 6f), new Vector3(0.2f, 8.5f, 24f), matLevel2Wall);
        Box(g, "Wall_E_s", new Vector3(46.1f, 23.75f, -1f), new Vector3(0.2f, 3.5f, 10f), matLevel2Wall);
        Box(g, "Wall_E_n", new Vector3(46.1f, 23.75f, 13f), new Vector3(0.2f, 3.5f, 10f), matLevel2Wall);

        // ---------- 出口台 + 终点房 ----------
        Box(g, "ExitLedge", L2Ledge, new Vector3(3.6f, 0.4f, 8f), matL2Ledge);
        Box(g, "ExitLedgeRim", new Vector3(42.44f, L2LedgeY + 0.02f, 6f),
            new Vector3(0.08f, 0.04f, 8f), matRimAmber, false);

        Box(g, "FinFloor", new Vector3(50f, 21.9f, 6f), new Vector3(8f, 0.2f, 8f), matLevel2Floor);
        Box(g, "FinCeil", new Vector3(50f, 26.1f, 6f), new Vector3(8f, 0.2f, 8f), matLevel2Wall);
        // 东墙：z[4,7] 开一个 3 米宽、3 米高的门洞 —— 走过去就是第 3 关
        Box(g, "Fin_E_S", new Vector3(54.1f, 24f, 2.95f), new Vector3(0.2f, 4.4f, 2.1f), matLevel2Wall);
        Box(g, "Fin_E_N", new Vector3(54.1f, 24f, 8.55f), new Vector3(0.2f, 4.4f, 3.1f), matLevel2Wall);
        Box(g, "Fin_E_Top", new Vector3(54.1f, 25.6f, 5.5f), new Vector3(0.2f, 1.2f, 3f), matLevel2Wall);
        Box(g, "Fin_N", new Vector3(50f, 24f, 10.1f), new Vector3(8f, 4.4f, 0.2f), matLevel2Wall);
        Box(g, "Fin_S", new Vector3(50f, 24f, 1.9f), new Vector3(8f, 4.4f, 0.2f), matLevel2Wall);

        // ---------- 第一对门（青色） ----------
        var a1 = new GameObject("PortalA1_Shaft");
        a1.transform.SetParent(g, false);
        a1.transform.position = L2A1;
        a1.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);      // 法线朝上

        var b1 = new GameObject("PortalB1_Ceiling");
        b1.transform.SetParent(g, false);
        b1.transform.position = L2B1;
        b1.transform.rotation = Quaternion.Euler(90f, 0f, 0f);       // 法线朝下

        // 两个洞各自框一圈：青色的 A1，琥珀色的 A2（中间那 1.6m 是实地）
        RimRing(g, "RimA1", new Vector3(L2A1.x, 0.03f, L2A1.z), matRimCyan);
        RimRing(g, "RimA2", new Vector3(L2A2.x, 0.03f, L2A2.z), matRimAmber);
        RimRing(g, "RimB1", new Vector3(L2B1.x, L2CeilY - 0.03f, L2B1.z), matRimCyan);

        var screenA1 = PortalScreen(a1.transform, "PortalScreen_L2A", matScreenL2A, PortalSize);
        var screenB1 = PortalScreen(b1.transform, "PortalScreen_L2B", matScreenL2B, PortalSize);

        var camShaft = PortalCamera(g, "PortalCamera_L2_Shaft",
            AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL2Shaft));
        var syncL2A = camShaft.gameObject.AddComponent<PortalCameraSync>();
        syncL2A.playerCamera = mainCamera.transform;
        syncL2A.portalA = a1.transform;
        syncL2A.portalB = b1.transform;
        syncL2A.portalCamera = camShaft;
        syncL2A.portalSize = PortalSize;
        syncL2A.screen = screenA1.GetComponent<Renderer>();

        var camCeil = PortalCamera(g, "PortalCamera_L2_Ceiling",
            AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL2Ceil));
        var syncL2B = camCeil.gameObject.AddComponent<PortalCameraSync>();
        syncL2B.playerCamera = mainCamera.transform;
        syncL2B.portalA = b1.transform;
        syncL2B.portalB = a1.transform;
        syncL2B.portalCamera = camCeil;
        syncL2B.portalSize = PortalSize;
        syncL2B.screen = screenB1.GetComponent<Renderer>();

        // ---------- 第二对门（琥珀） ----------
        var a2 = new GameObject("PortalA2_LaunchIn");
        a2.transform.SetParent(g, false);
        a2.transform.position = L2A2;
        a2.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);      // 法线朝上

        var b2 = new GameObject("PortalB2_LaunchOut");
        b2.transform.SetParent(g, false);
        b2.transform.position = L2B2;
        b2.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);      // 法线朝上

        RimRing(g, "RimB2", new Vector3(L2B2.x, 0.03f, L2B2.z), matRimAmber);

        var screenA2 = PortalScreen(a2.transform, "PortalScreen_L2C", matScreenL2C, PortalSize);
        var screenB2 = PortalScreen(b2.transform, "PortalScreen_L2D", matScreenL2D, PortalSize);

        var camLaunch = PortalCamera(g, "PortalCamera_L2_Launch",
            AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL2Launch));
        var syncL2C = camLaunch.gameObject.AddComponent<PortalCameraSync>();
        syncL2C.playerCamera = mainCamera.transform;
        syncL2C.portalA = a2.transform;
        syncL2C.portalB = b2.transform;
        syncL2C.portalCamera = camLaunch;
        syncL2C.portalSize = PortalSize;
        syncL2C.screen = screenA2.GetComponent<Renderer>();

        var camPad = PortalCamera(g, "PortalCamera_L2_Pad",
            AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL2Pad));
        var syncL2D = camPad.gameObject.AddComponent<PortalCameraSync>();
        syncL2D.playerCamera = mainCamera.transform;
        syncL2D.portalA = b2.transform;
        syncL2D.portalB = a2.transform;
        syncL2D.portalCamera = camPad;
        syncL2D.portalSize = PortalSize;
        syncL2D.screen = screenB2.GetComponent<Renderer>();

        // ---------- 穿越：坠落井 / 弹射 / 掉回来自动再弹 ----------
        var pc = mainCamera.GetComponentInParent<PlayerController>();

        var tShaft = new GameObject("PortalLaunch_Shaft").AddComponent<PortalVerticalLaunch>();
        tShaft.transform.SetParent(g, false);
        tShaft.portalA = a1.transform;
        tShaft.portalB = b1.transform;
        tShaft.portalSize = PortalSize;
        tShaft.eye = mainCamera.transform;
        tShaft.player = pc;
        // 眼睛正好落在出口门面上，进出门的能量对得上，不会每绕一圈多出速度
        tShaft.exitOffset = 0f;
        tShaft.cooldown = 0.3f;

        var tUp = new GameObject("PortalLaunch_Up").AddComponent<PortalVerticalLaunch>();
        tUp.transform.SetParent(g, false);
        tUp.portalA = a2.transform;
        tUp.portalB = b2.transform;
        tUp.portalSize = PortalSize;
        tUp.eye = mainCamera.transform;
        tUp.player = pc;
        tUp.exitOffset = 0f;
        tUp.cooldown = 0.25f;
        // 上限 35：弹出后眼睛最高到 30.6 米（脚 29 米），头顶离天花板还有 3 米
        tUp.maxLaunchSpeed = 35f;

        var tBack = new GameObject("PortalLaunch_Back").AddComponent<PortalVerticalLaunch>();
        tBack.transform.SetParent(g, false);
        tBack.portalA = b2.transform;
        tBack.portalB = a2.transform;
        tBack.portalSize = PortalSize;
        tBack.eye = mainCamera.transform;
        tBack.player = pc;
        tBack.exitOffset = 0f;
        tBack.cooldown = 0.25f;

        // ---------- 终点触发 ----------
        var exitGo = new GameObject("Level2Exit");
        exitGo.transform.SetParent(g, false);
        exitGo.transform.position = new Vector3(50f, 23.2f, 6f);
        var ec = exitGo.AddComponent<BoxCollider>();
        ec.isTrigger = true;
        ec.size = new Vector3(7f, 3f, 7f);
        exitGo.AddComponent<Level2Exit>();

        // ---------- 光 ----------
        PointLight(root, "L2Light_Entry", new Vector3(20f, 4f, 14f), new Color(1f, 0.94f, 0.84f), 2.6f, 26f);
        PointLight(root, "L2Light_Portal", new Vector3(31f, 5f, 6f), new Color(0.80f, 0.95f, 1f), 2.2f, 26f);
        PointLight(root, "L2Light_Launch", new Vector3(38f, 4f, 6f), new Color(1f, 0.80f, 0.55f), 2.0f, 22f);
        PointLight(root, "L2Light_West", new Vector3(22f, 10f, 2f), new Color(0.85f, 0.92f, 1f), 2.2f, 30f);
        PointLight(root, "L2Light_Mid", new Vector3(34f, 15f, 6f), new Color(0.85f, 0.92f, 1f), 2.6f, 40f);
        PointLight(root, "L2Light_Mid2", new Vector3(34f, 26f, 6f), new Color(0.90f, 0.95f, 1f), 2.2f, 32f);
        PointLight(root, "L2Light_Top", new Vector3(30f, 32f, 6f), new Color(0.90f, 0.95f, 1f), 1.6f, 24f);
        PointLight(root, "L2Light_Exit", new Vector3(43f, 24f, 6f), new Color(1f, 0.72f, 0.40f), 2.2f, 22f);
        PointLight(root, "L2Light_Finish", new Vector3(50f, 24.5f, 6f), new Color(0.75f, 1f, 0.85f), 2.2f, 16f);

        // ---------- 地面指引箭头：进门之后朝传送门那边 ----------
        Box(g, "L2Arrow_1", new Vector3(24f, 0.011f, 6f), new Vector3(0.9f, 0.02f, 0.12f), matRimCyan, false);
        Box(g, "L2Arrow_2", new Vector3(26f, 0.011f, 6f), new Vector3(0.9f, 0.02f, 0.12f), matRimCyan, false);
        Box(g, "L2Arrow_3", new Vector3(28f, 0.011f, 6f), new Vector3(0.9f, 0.02f, 0.12f), matRimCyan, false);
    }

    /// <summary>洞口四周的四根发光条（y 由调用者给，正好压在洞口的上下表面）。</summary>
    static void RimRing(Transform parent, string prefix, Vector3 c, Material m,
                        float halfW = 1.2f, float halfD = 1.2f)
    {
        float bar = 0.14f;
        float th = 0.05f;
        Box(parent, prefix + "_X1", new Vector3(c.x - halfW - bar * 0.5f, c.y, c.z),
            new Vector3(bar, th, halfD * 2f + bar * 2f), m, false);
        Box(parent, prefix + "_X2", new Vector3(c.x + halfW + bar * 0.5f, c.y, c.z),
            new Vector3(bar, th, halfD * 2f + bar * 2f), m, false);
        Box(parent, prefix + "_Z1", new Vector3(c.x, c.y, c.z - halfD - bar * 0.5f),
            new Vector3(halfW * 2f + bar * 2f, th, bar), m, false);
        Box(parent, prefix + "_Z2", new Vector3(c.x, c.y, c.z + halfD + bar * 0.5f),
            new Vector3(halfW * 2f + bar * 2f, th, bar), m, false);
    }

    /// <summary>一块玻璃面片 + 隐形碰撞盒（面片法线朝 local +Z）。</summary>
    static void GlassPiece(Transform parent, string name, Vector3 center, Vector3 size, Vector3 euler)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.rotation = Quaternion.Euler(euler);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        go.AddComponent<MeshFilter>().sharedMesh = quadMesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = matGlass;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;

        var colGo = new GameObject(name + "_Collider");
        colGo.transform.SetParent(parent, false);
        colGo.transform.position = center;
        colGo.transform.rotation = Quaternion.Euler(euler);
        colGo.AddComponent<BoxCollider>().size = new Vector3(size.x, size.y, Mathf.Max(0.3f, size.z));
    }

    static GameObject PortalScreen(Transform portal, string name, Material mat, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(portal, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        go.AddComponent<MeshFilter>().sharedMesh = quadMesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    static GameObject PortalScreen(Transform portal, string name, Material mat)
    {
        return PortalScreen(portal, name, mat, PortalSize);
    }

    static Camera PortalCamera(Transform parent, string name, RenderTexture rt)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var cam = go.AddComponent<Camera>();
        cam.targetTexture = rt;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.03f, 0.04f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 400f;
        cam.fieldOfView = 60f;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        return cam;
    }

    // =============================================================
    static void BuildLights(Transform root)
    {
        var sun = new GameObject("Directional Light");
        sun.transform.SetParent(root, false);
        var l = sun.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(1f, 0.96f, 0.90f);
        l.intensity = 0.9f;
        l.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(52f, -38f, 0f);

        PointLight(root, "CorridorLight", new Vector3(0f, 3.2f, 7f), new Color(1f, 0.94f, 0.84f), 1.2f, 13f);
        PointLight(root, "ChamberLight", new Vector3(0f, 4.4f, 22f), new Color(0.72f, 0.92f, 1f), 1.3f, 15f);
        PointLight(root, "RoomBLight", new Vector3(7.5f, 3.2f, 24f), new Color(1f, 0.88f, 0.72f), 1.4f, 22f);
    }

    static void PointLight(Transform parent, string name, Vector3 pos, Color c, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    // =============================================================
    static void BuildHudAndZones(Transform root)
    {
        var hud = new GameObject("TutorialHUD");
        hud.transform.SetParent(root, false);
        hud.AddComponent<TutorialHUD>();

        var g = new GameObject("TutorialZones").transform;
        g.SetParent(root, false);

        Zone(g, "Zone_Move", new Vector3(0f, 1.5f, 1.5f), new Vector3(4f, 3f, 7f),
             "【新手指引】WASD 移动，鼠标环视。\n走到走廊尽头那扇发光的门，就算过关。");

        Zone(g, "Zone_Step", new Vector3(0f, 1.5f, 7f), new Vector3(4f, 3f, 4f),
             "前方是 0.6 米高的台阶：按 空格 跳上去。");

        Zone(g, "Zone_Ledge", new Vector3(0f, 2f, 15.3f), new Vector3(4f, 4f, 5.4f),
             "1 米高的台子：再跳一次，站上去再往下跳就继续往前。");

        Zone(g, "Zone_Chamber", new Vector3(0f, 3f, 19.6f), new Vector3(6f, 6f, 3.2f),
             "看脚下：地板上那个正方形洞就是传送门。\n右边那面墙是透明的 —— 隔壁房间的天花板上，有一扇一模一样的门。",
             true);

        Zone(g, "Zone_Hole", new Vector3(0f, 3f, 23.4f), new Vector3(6f, 6f, 5f),
             "跳进洞里。你会从隔壁房间的天花板掉下来。");

        Zone(g, "Zone_RoomB", new Vector3(9f, 1f, 24f), new Vector3(12f, 2f, 12f),
             "欢迎来到隔壁房间 —— 你是从天花板上的传送门掉下来的。\n新手指引完成！按 R 重新开始，或走向绿色的出口。");

        Zone(g, "Zone_Exit", new Vector3(14.3f, 1.4f, 24f), new Vector3(2f, 2.8f, 4f),
             "绿色的门通向第一关 —— 走进去。");

        // ---------------- 第一关 ----------------
        Zone(g, "Zone_L1_Entry", new Vector3(17.6f, 2f, 24f), new Vector3(4.8f, 4f, 9f),
             "【第一关】右边那面透明墙后面有个按钮，人过不去。\n地上这个橙色箱子可以搬：按 E 拿起，再按 E 放下。",
             true);

        Zone(g, "Zone_L1_Portal", new Vector3(20.5f, 1.4f, 24f), new Vector3(4.4f, 2.8f, 6f),
             "地板上这个发光的方洞是传送门，它通到玻璃墙后面的天花板。\n把箱子丢进去，它会从那边掉下来砸中按钮 —— 别自己跳进去，你会被卡在墙后面。");

        Zone(g, "Zone_L1_Gate", new Vector3(19f, 1.6f, 19.3f), new Vector3(2.6f, 3.2f, 2.6f),
             "出口。南墙上这扇门要等按钮点亮之后才会收进地板。");

        // ---------------- 第二关 ----------------
        Zone(g, "Zone_L2_Entry", new Vector3(19f, 1.8f, 14.5f), new Vector3(6f, 3.6f, 6f),
             "【第二关】34 米高的竖井。地板上有三个洞：最左边那个是青色的，右边两个是琥珀色的。",
             true);

        Zone(g, "Zone_L2_Shaft", new Vector3(30f, 2.4f, 6f), new Vector3(6f, 4.8f, 6f),
             "青色那对门上下对齐 —— 跳进青色那个洞，你会一圈一圈往下掉，越掉越快。");

        Zone(g, "Zone_L2_Switch", new Vector3(34f, 2.4f, 6f), new Vector3(7f, 4.8f, 6f),
             "掉到底的时候按 A/D 把自己挪进旁边琥珀色的门：\n它会把你垂直弹上去，一直弹到 30 米。");

        Zone(g, "Zone_L2_Air", new Vector3(38f, 3f, 6f), new Vector3(4f, 6f, 6f),
             "弹起来以后别松手：在空中按 D 往右边飘，落到右上角那个台子上。");

        Zone(g, "Zone_L2_Exit", new Vector3(44f, 24.5f, 6f), new Vector3(6f, 5f, 8f),
             "台子尽头就是出口 —— 走进去。");
    }

    static void Zone(Transform parent, string name, Vector3 center, Vector3 size, string msg, bool checkpoint = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center;

        var bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = Vector3.zero;
        bc.size = size;

        var z = go.AddComponent<TutorialZone>();
        z.message = msg;
        z.isCheckpoint = checkpoint;
    }

    // =============================================================
    static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat, bool keepCollider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = size;

        var mr = go.GetComponent<MeshRenderer>();
        if (mat != null) mr.sharedMaterial = mat;

        if (!keepCollider)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }

        return go;
    }

    static void AddSceneToBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool found = false;
        foreach (var s in list)
            if (s.path == ScenePath) { s.enabled = true; found = true; }

        if (!found) list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
