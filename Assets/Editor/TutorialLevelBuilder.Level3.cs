using UnityEditor;
using UnityEngine;

/// <summary>
/// 第三关「四秒半」的程序化生成。
///
/// 拆成 partial 只是不想让 TutorialLevelBuilder.cs 再长下去，
/// 构建入口仍然只有一个：TutorialLevelBuilder.Build()。
///
/// 只用已经跑通过的机制，没有引入新的传送门数学：
///   1) 地板门 ↔ 天花板门（第 0/1 关那套 PortalTeleport + PortalCameraSync）；
///   2) 洞口发光边框 RimRing；
///   3) 存档点 / 提示区 TutorialZone；
///   4) 计时开关 TimedSwitch：踩一下，门开固定秒数。
/// </summary>
public partial class TutorialLevelBuilder
{
    // =============================================================
    // 房间 x[54,80] z[-12,12]，地面 22 米（和第 2 关终点房同高），净高 14 米
    // 西墙就是第 2 关终点房的东墙（门洞 z[4,7] × y[22,25] 已经开好），从那儿走进来
    //
    //   开关在西南角，出口门在正东墙 —— 直线 24.7 米，跑过去 5.5 秒，门只开 4.5 秒。
    //   开关旁边 6 米有一扇地板门，钻下去从「门口正上方的天花板」掉出来：
    //   1.3 秒走到门 + 0.4 秒掉进去 + 1.2 秒落地 + 0.5 秒进门 —— 3.4 秒，够。
    // =============================================================
    const float L3Y = 22f;        // 地面高度
    const float L3H = 14f;        // 净高
    static readonly Vector3 L3Plate    = new Vector3(56f, L3Y, -8f);            // 计时开关的盘子
    static readonly Vector3 L3ShortIn  = new Vector3(56f, L3Y, -2f);            // 地板上的捷径门（开关旁边）
    static readonly Vector3 L3ShortOut = new Vector3(78f, L3Y + L3H, -2f);      // 门口正上方的天花板
    static readonly Vector3 L3Gate     = new Vector3(80f, L3Y, -2f);            // 出口门洞

    const string RtL3Short = "Assets/Level/RT_L3_Short.renderTexture";
    const string RtL3ShortBack = "Assets/Level/RT_L3_ShortBack.renderTexture";

    static Material matL3Floor, matL3Wall, matRimGreen, matScreenL3A, matScreenL3B;

    // =============================================================
    // 资源
    // =============================================================
    /// <summary>门在远处，512 就够看清「洞里映的是什么」，省一半显存。</summary>
    static RenderTexture SmallRT(string path, string name)
    {
        var rt = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
        rt.name = name;
        rt.antiAliasing = 1;
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(rt, path);
        return rt;
    }

    static void PrepareLevelThreeAssets()
    {
        // 暖色调：和前面几关的冷灰区分开，进门就知道换关卡了
        matL3Floor = Mat("Mat_Level3Floor", new Color(0.29f, 0.27f, 0.23f), 0.24f);
        matL3Wall = Mat("Mat_Level3Wall", new Color(0.34f, 0.33f, 0.29f), 0.16f);
        matRimGreen = UnlitMat("Mat_Rim_Green", new Color(0.35f, 1f, 0.55f));

        var rtShort = SmallRT(RtL3Short, "RT_L3_Short");
        var rtShortBack = SmallRT(RtL3ShortBack, "RT_L3_ShortBack");
        matScreenL3A = ScreenMat("Mat_PortalScreen_L3A", rtShort, new Color(0.80f, 1f, 0.88f), 0.12f);
        matScreenL3B = ScreenMat("Mat_PortalScreen_L3B", rtShortBack, new Color(0.80f, 1f, 0.88f), 0.12f);
    }

    // =============================================================
    // 第三关
    // =============================================================
    static void BuildLevelThree(Transform root, Camera mainCamera)
    {
        var g = new GameObject("RoomE").transform;
        g.SetParent(root, false);

        const float y0 = L3Y;
        const float h = L3H;
        float fy = y0 - 0.1f;     // 地板中心：顶面正好 22 米，和第 2 关终点房齐平

        // ---------- 地板：开关旁边留一个 2.4×2.4 的洞（捷径门） ----------
        // 洞 x[54.8,57.2] z[-3.2,-0.8]，中心 (56,-2)
        Box(g, "Floor_S", new Vector3(67f, fy, -7.6f), new Vector3(26f, 0.2f, 8.8f), matL3Floor);
        Box(g, "Floor_N", new Vector3(67f, fy, 5.6f), new Vector3(26f, 0.2f, 12.8f), matL3Floor);
        Box(g, "Floor_M1", new Vector3(54.4f, fy, -2f), new Vector3(0.8f, 0.2f, 2.4f), matL3Floor);
        Box(g, "Floor_M2", new Vector3(68.6f, fy, -2f), new Vector3(22.8f, 0.2f, 2.4f), matL3Floor);

        // ---------- 墙 ----------
        Box(g, "Wall_S", new Vector3(67f, y0 + h * 0.5f, -12.1f), new Vector3(26f, h, 0.2f), matL3Wall);
        Box(g, "Wall_N", new Vector3(67f, y0 + h * 0.5f, 12.1f), new Vector3(26f, h, 0.2f), matL3Wall);

        // 西墙：z[1.9,10.1] 这一段是第 2 关终点房那面墙（门洞已经开好），
        // 这里只补它没盖住的部分 —— z<1.9 的整面、z>10.1 的整面、以及 26.2 米以上的 9.8 米
        Box(g, "Wall_W_S", new Vector3(54.1f, y0 + h * 0.5f, -5.05f), new Vector3(0.2f, h, 14.1f), matL3Wall);
        Box(g, "Wall_W_N", new Vector3(54.1f, y0 + h * 0.5f, 11.05f), new Vector3(0.2f, h, 2.1f), matL3Wall);
        Box(g, "Wall_W_Up", new Vector3(54.1f, 31.1f, 6f), new Vector3(0.2f, 9.8f, 8.2f), matL3Wall);

        // 东墙：z[-3.2,-0.8] × y[22,25] 是出口门洞
        Box(g, "Wall_E_S", new Vector3(80.1f, y0 + h * 0.5f, -7.65f), new Vector3(0.2f, h, 8.9f), matL3Wall);
        Box(g, "Wall_E_N", new Vector3(80.1f, y0 + h * 0.5f, 5.65f), new Vector3(0.2f, h, 12.9f), matL3Wall);
        Box(g, "Wall_E_Top", new Vector3(80.1f, y0 + 8.5f, -2f), new Vector3(0.2f, 11f, 2.4f), matL3Wall);

        // ---------- 天花板：只在「门口正上方」留一个 2.4×2.4 的洞（捷径的出口） ----------
        Box(g, "Ceil_S", new Vector3(67f, y0 + h + 0.1f, -7.6f), new Vector3(26f, 0.2f, 8.8f), matL3Wall);
        Box(g, "Ceil_N", new Vector3(67f, y0 + h + 0.1f, 5.6f), new Vector3(26f, 0.2f, 12.8f), matL3Wall);
        Box(g, "Ceil_M1", new Vector3(65.4f, y0 + h + 0.1f, -2f), new Vector3(22.8f, 0.2f, 2.4f), matL3Wall);
        Box(g, "Ceil_M2", new Vector3(79.6f, y0 + h + 0.1f, -2f), new Vector3(0.8f, 0.2f, 2.4f), matL3Wall);

        // ---------- 出口门洞：门框 + 门板 + 顶上的绿光条 ----------
        Box(g, "GateFrame_T", new Vector3(80f, y0 + 3.06f, -2f), new Vector3(0.26f, 0.16f, 2.7f), matGateFrame, false);
        Box(g, "GateFrame_S", new Vector3(80f, y0 + 1.5f, -3.32f), new Vector3(0.26f, 3f, 0.16f), matGateFrame, false);
        Box(g, "GateFrame_N", new Vector3(80f, y0 + 1.5f, -0.68f), new Vector3(0.26f, 3f, 0.16f), matGateFrame, false);
        // 注意：第 1 关也有一块 GatePanel，这里必须换个名字，否则用名字找门板的工具会拿错
        var gatePanel = Box(g, "GatePanel_L3", new Vector3(80f, y0 + 1.5f, -2f), new Vector3(0.12f, 2.9f, 2.4f), matGatePanel);
        Box(g, "GateGlow", new Vector3(80f, y0 + 2.96f, -2f), new Vector3(0.08f, 0.05f, 2.3f), matGateGlow, false);

        // ---------- 计时开关（盘子 + 指使门板的灯） ----------
        var swGo = new GameObject("TimedSwitch");
        swGo.transform.SetParent(g, false);
        swGo.transform.position = L3Plate;

        var swCol = swGo.AddComponent<BoxCollider>();
        swCol.isTrigger = true;
        swCol.center = new Vector3(0f, 0.5f, 0f);
        swCol.size = new Vector3(2.4f, 1.2f, 2.4f);

        var plate = Box(swGo.transform, "Plate", new Vector3(56f, y0 + 0.06f, -8f),
                        new Vector3(2.2f, 0.12f, 2.2f), matPlateIdle);
        Box(swGo.transform, "PlateBase", new Vector3(56f, y0 + 0.02f, -8f),
            new Vector3(2.5f, 0.04f, 2.5f), matAccent, false);

        var lampGo = new GameObject("SwitchLamp");
        lampGo.transform.SetParent(g, false);
        lampGo.transform.position = new Vector3(56f, y0 + 2.6f, -8f);
        var lamp = lampGo.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.30f, 0.25f);
        lamp.intensity = 1.3f;
        lamp.range = 9f;
        lamp.shadows = LightShadows.None;

        var sw = swGo.AddComponent<TimedSwitch>();
        sw.plate = plate.transform;
        sw.plateRenderer = plate.GetComponent<MeshRenderer>();
        sw.idleMaterial = matPlateIdle;
        sw.activeMaterial = matPlateActive;
        sw.gatePanel = gatePanel.transform;
        sw.gateSlide = -3f;
        sw.openSeconds = 4.5f;
        sw.indicator = lamp;
        sw.message = "门开了 —— 4.5 秒。跑过去来不及，钻地上的门。";

        // ---------- 捷径：地板门（开关旁）→ 门口上方的天花板 ----------
        RimRing(g, "RimShort", new Vector3(L3ShortIn.x, y0 + 0.03f, L3ShortIn.z), matRimGreen);
        RimRing(g, "RimShortUp", new Vector3(L3ShortOut.x, y0 + h - 0.03f, L3ShortOut.z), matRimGreen);

        var shortIn = PortalNode(g, "PortalL3_ShortIn", L3ShortIn, -90f);
        var shortOut = PortalNode(g, "PortalL3_ShortOut", L3ShortOut, 90f);
        PortalPair(g, "L3Short", shortIn, shortOut, PortalSize,
                   matScreenL3A, matScreenL3B,
                   AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL3Short),
                   AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL3ShortBack),
                   mainCamera.transform);
        PlayerPortal(g, "PortalTeleport_L3Short", shortIn, shortOut, PortalSize, mainCamera);

        // ---------- 终点小间 ----------
        Box(g, "FinFloor", new Vector3(83f, fy, 0f), new Vector3(6f, 0.2f, 8f), matL3Floor);
        Box(g, "FinCeil", new Vector3(83f, y0 + 4.1f, 0f), new Vector3(6f, 0.2f, 8f), matL3Wall);
        // 东墙：z[-4,0] × y[22,25] 是通往第四关的门洞，其余封住
        Box(g, "Fin_E_S", new Vector3(86.1f, y0 + 2f, 2f), new Vector3(0.2f, 4f, 4f), matL3Wall);
        Box(g, "Fin_E_Top", new Vector3(86.1f, y0 + 3.5f, -2f), new Vector3(0.2f, 1f, 4f), matL3Wall);
        Box(g, "Fin_N", new Vector3(83f, y0 + 2f, 4.1f), new Vector3(6f, 4f, 0.2f), matL3Wall);
        Box(g, "Fin_S", new Vector3(83f, y0 + 2f, -4.1f), new Vector3(6f, 4f, 0.2f), matL3Wall);

        var exitGo = new GameObject("Level3Exit");
        exitGo.transform.SetParent(g, false);
        exitGo.transform.position = new Vector3(83f, y0 + 1.4f, 0f);
        var exitCol = exitGo.AddComponent<BoxCollider>();
        exitCol.isTrigger = true;
        exitCol.size = new Vector3(5f, 2.8f, 6f);
        var exit = exitGo.AddComponent<LevelExit>();
        exit.message = "第三关完成 —— 你没有跑，你是被门送过去的。";

        // ---------- 光 ----------
        PointLight(root, "L3Light_Entry", new Vector3(58f, y0 + 3.6f, 5f), new Color(1f, 0.92f, 0.82f), 2.4f, 20f);
        PointLight(root, "L3Light_Switch", new Vector3(56f, y0 + 3.2f, -8f), new Color(1f, 0.88f, 0.70f), 1.8f, 16f);
        PointLight(root, "L3Light_Mid", new Vector3(67f, y0 + 6f, 0f), new Color(0.86f, 0.92f, 1f), 2.6f, 34f);
        PointLight(root, "L3Light_Gate", new Vector3(77f, y0 + 4f, -2f), new Color(0.75f, 1f, 0.86f), 2.2f, 18f);
        PointLight(root, "L3Light_Finish", new Vector3(83f, y0 + 3f, 0f), new Color(0.75f, 1f, 0.85f), 1.8f, 12f);

        // ---------- 提示区 / 存档点 ----------
        var zones = new GameObject("Level3Zones").transform;
        zones.SetParent(root, false);

        Zone(zones, "Zone_L3_Entry", new Vector3(58f, y0 + 1.8f, 5.5f), new Vector3(7f, 3.6f, 6f),
             "【第三关】开关只把门开 4.5 秒，从开关跑到门要 5.5 秒。\n所以别跑 —— 让门替你跑。", true);

        Zone(zones, "Zone_L3_Switch", new Vector3(56f, y0 + 1.5f, -8f), new Vector3(4f, 3f, 4f),
             "踩一下就行，不用一直站着。");

        Zone(zones, "Zone_L3_Hole", new Vector3(56f, y0 + 1.5f, -2f), new Vector3(4f, 3f, 4f),
             "绿框这扇门，出口在门口正上方的天花板。");

        Zone(zones, "Zone_L3_Gate", new Vector3(78.6f, y0 + 1.5f, -2f), new Vector3(3f, 3f, 3.4f),
             "门开着的时候走进去。");
    }

    // =============================================================
    // 小工具（第三关专用）
    // =============================================================
    /// <summary>造一个门节点：pitch -90 = 地板门（法线朝上），+90 = 天花板门（法线朝下），yaw 用来做竖直的墙门。</summary>
    static Transform PortalNode(Transform parent, string name, Vector3 pos, float pitchDeg, float yawDeg = 0f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(pitchDeg, yawDeg, 0f);
        return go.transform;
    }

    /// <summary>A 侧与 B 侧各挂一块门面 + 一台门后相机（和第一、二关的写法一致）。</summary>
    static void PortalPair(Transform parent, string tag, Transform a, Transform b, Vector2 size,
                           Material screenMatA, Material screenMatB,
                           RenderTexture rtA, RenderTexture rtB,
                           Transform playerCamera)
    {
        var screenA = PortalScreen(a, "PortalScreen_" + tag + "_A", screenMatA, size);
        var screenB = PortalScreen(b, "PortalScreen_" + tag + "_B", screenMatB, size);

        var camA = PortalCamera(parent, "PortalCamera_" + tag + "_A", rtA);
        var syncA = camA.gameObject.AddComponent<PortalCameraSync>();
        syncA.playerCamera = playerCamera;
        syncA.portalA = a;
        syncA.portalB = b;
        syncA.portalCamera = camA;
        syncA.portalSize = size;
        syncA.screen = screenA.GetComponent<Renderer>();

        var camB = PortalCamera(parent, "PortalCamera_" + tag + "_B", rtB);
        var syncB = camB.gameObject.AddComponent<PortalCameraSync>();
        syncB.playerCamera = playerCamera;
        syncB.portalA = b;
        syncB.portalB = a;
        syncB.portalCamera = camB;
        syncB.portalSize = size;
        syncB.screen = screenB.GetComponent<Renderer>();
    }

    /// <summary>玩家穿门（地板门 → 天花板门，和第 1 关同一套）。</summary>
    static void PlayerPortal(Transform parent, string name, Transform a, Transform b, Vector2 size, Camera mainCamera)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<PortalTeleport>();
        t.portalA = a;
        t.portalB = b;
        t.portalSize = size;
        t.eye = mainCamera.transform;
        t.player = mainCamera.GetComponentInParent<PlayerController>();
        t.exitOffset = 0.4f;
        t.cooldown = 0.3f;
    }
}
