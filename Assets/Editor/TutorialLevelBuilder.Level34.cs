using UnityEditor;
using UnityEngine;

/// <summary>
/// 第 3 关「三门之谜」与第 4 关「四秒半」的程序化生成。
///
/// 拆成 partial 只是不想让 TutorialLevelBuilder.cs 再长下去，
/// 构建入口仍然只有一个：TutorialLevelBuilder.Build()。
///
/// 两关都只用已经跑通过的机制，没有引入新的传送门数学：
///   1) 地板门 ↔ 天花板门（第 0/1 关那套 PortalTeleport + PortalCameraSync）；
///   2) 洞口发光边框 RimRing；
///   3) 存档点 / 提示区 TutorialZone。
/// 只有第 4 关多了一个新机关 TimedSwitch：踩一下，门开固定秒数。
/// </summary>
public partial class TutorialLevelBuilder
{
    // =============================================================
    // 常量：第 3 关
    //   房间 x[54,86] z[-4,8]，地面 22 米（和第 2 关终点房同高），净高 6 米
    //   地板上三个 2.4×2.4 的洞：只有一个是真出口
    // =============================================================
    const float L3Y = 22f;
    static readonly Vector3 L3HoleTrue = new Vector3(62f, 22f, 2f);   // 真出口 → 第 4 关天花板
    static readonly Vector3 L3HoleLoop = new Vector3(70f, 22f, 2f);   // 绕回入口
    static readonly Vector3 L3HoleFake = new Vector3(78f, 22f, 2f);   // 真洞：掉出世界
    static readonly Vector3 L3LoopOut = new Vector3(56.8f, 28f, 2f);  // 绕回门的出口：入口正上方

    // =============================================================
    // 常量：第 4 关
    //   房间 x[92,118] z[-12,12]，地面 0，净高 14 米
    //   开关在西南角，出口门在正东墙 —— 直线 24.7 米，门只开 4.5 秒
    // =============================================================
    static readonly Vector3 L4CeilIn = new Vector3(100f, 14f, -2f);   // 从第 3 关掉下来的落点
    static readonly Vector3 L4ShortIn = new Vector3(94f, 0f, -2f);    // 地上的捷径门（开关旁边）
    static readonly Vector3 L4ShortOut = new Vector3(116f, 14f, -2f); // 门口正上方的天花板
    static readonly Vector3 L4Gate = new Vector3(118f, 0f, -2f);      // 出口门洞
    static readonly Vector3 L4Plate = new Vector3(94f, 0f, -8f);      // 计时开关的盘子

    const string RtL3True = "Assets/Level/RT_L3_True.renderTexture";
    const string RtL3TrueBack = "Assets/Level/RT_L3_TrueBack.renderTexture";
    const string RtL3Loop = "Assets/Level/RT_L3_Loop.renderTexture";
    const string RtL3LoopBack = "Assets/Level/RT_L3_LoopBack.renderTexture";
    const string RtL4Short = "Assets/Level/RT_L4_Short.renderTexture";
    const string RtL4ShortBack = "Assets/Level/RT_L4_ShortBack.renderTexture";

    static Material matL3Floor, matL3Wall, matL4Floor, matL4Wall, matRimRed, matRimGreen,
                    matScreenL3A, matScreenL3B, matScreenL3C, matScreenL3D,
                    matScreenL4A, matScreenL4B;

    // =============================================================
    // 资源
    // =============================================================
    /// <summary>第 3、4 关的门都在远处，512 就够看清"洞里映的是什么"，省一半显存。</summary>
    static RenderTexture SmallRT(string path, string name)
    {
        var rt = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
        rt.name = name;
        rt.antiAliasing = 1;
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(rt, path);
        return rt;
    }

    static void PrepareLevelThreeFourAssets()
    {
        matL3Floor = Mat("Mat_Level3Floor", new Color(0.25f, 0.27f, 0.31f), 0.22f);
        matL3Wall = Mat("Mat_Level3Wall", new Color(0.34f, 0.36f, 0.42f), 0.16f);
        matL4Floor = Mat("Mat_Level4Floor", new Color(0.29f, 0.27f, 0.23f), 0.24f);
        matL4Wall = Mat("Mat_Level4Wall", new Color(0.34f, 0.33f, 0.29f), 0.16f);
        matRimRed = UnlitMat("Mat_Rim_Red", new Color(1f, 0.26f, 0.22f));
        matRimGreen = UnlitMat("Mat_Rim_Green", new Color(0.35f, 1f, 0.55f));

        var rtTrue = SmallRT(RtL3True, "RT_L3_True");
        var rtTrueBack = SmallRT(RtL3TrueBack, "RT_L3_TrueBack");
        var rtLoop = SmallRT(RtL3Loop, "RT_L3_Loop");
        var rtLoopBack = SmallRT(RtL3LoopBack, "RT_L3_LoopBack");
        var rtShort = SmallRT(RtL4Short, "RT_L4_Short");
        var rtShortBack = SmallRT(RtL4ShortBack, "RT_L4_ShortBack");

        matScreenL3A = ScreenMat("Mat_PortalScreen_L3A", rtTrue, new Color(0.78f, 0.95f, 1f), 0.10f);
        matScreenL3B = ScreenMat("Mat_PortalScreen_L3B", rtTrueBack, new Color(0.78f, 0.95f, 1f), 0.10f);
        matScreenL3C = ScreenMat("Mat_PortalScreen_L3C", rtLoop, new Color(1f, 0.86f, 0.72f), 0.10f);
        matScreenL3D = ScreenMat("Mat_PortalScreen_L3D", rtLoopBack, new Color(1f, 0.86f, 0.72f), 0.10f);
        matScreenL4A = ScreenMat("Mat_PortalScreen_L4A", rtShort, new Color(0.80f, 1f, 0.88f), 0.12f);
        matScreenL4B = ScreenMat("Mat_PortalScreen_L4B", rtShortBack, new Color(0.80f, 1f, 0.88f), 0.12f);
    }

    // =============================================================
    // 第 3 关：三门之谜
    //
    //   玩家从第 2 关终点房的东墙门洞进来，房间地板上并排三个洞。
    //   三个洞长得很像，区别只在「往下看能看见什么」：
    //     青框 → 第 4 关（暖色地面）
    //     琥珀框 → 自己刚进来的入口平台（往下看能看见自己的落脚点）
    //     红框 → 不是门，是一口 28 米深的井
    //   谜题就是「先看，再跳」。
    // =============================================================
    static void BuildLevelThree(Transform root, Camera mainCamera)
    {
        var g = new GameObject("RoomE").transform;
        g.SetParent(root, false);

        const float y0 = L3Y;
        const float h = 6f;
        float fy = y0 - 0.101f;   // 地板中心：顶面比 22 米低 1mm，和第 2 关终点房的地板错开

        // ---------- 地板（绕开三个洞） ----------
        Box(g, "Floor_S", new Vector3(69.95f, fy, -1.6f), new Vector3(32.1f, 0.2f, 4.8f), matL3Floor);
        Box(g, "Floor_N", new Vector3(69.95f, fy, 5.6f), new Vector3(32.1f, 0.2f, 4.8f), matL3Floor);
        Box(g, "Floor_1", new Vector3(57.35f, fy, 2f), new Vector3(6.9f, 0.2f, 2.4f), matL3Floor);
        Box(g, "Floor_2", new Vector3(66f, fy, 2f), new Vector3(5.6f, 0.2f, 2.4f), matL3Floor);
        Box(g, "Floor_3", new Vector3(74f, fy, 2f), new Vector3(5.6f, 0.2f, 2.4f), matL3Floor);
        Box(g, "Floor_4", new Vector3(82.6f, fy, 2f), new Vector3(6.8f, 0.2f, 2.4f), matL3Floor);

        // ---------- 墙 ----------
        Box(g, "Wall_N", new Vector3(69.95f, y0 + h * 0.5f, 8.1f), new Vector3(32.1f, h, 0.2f), matL3Wall);
        Box(g, "Wall_S", new Vector3(69.95f, y0 + h * 0.5f, -4.1f), new Vector3(32.1f, h, 0.2f), matL3Wall);
        Box(g, "Wall_E", new Vector3(86f, y0 + h * 0.5f, 2f), new Vector3(0.2f, h, 12.4f), matL3Wall);
        // 西墙：z[1.9,8.1] 这一段用的是第 2 关终点房那面墙（门洞已经在那边开好），
        // 这里只补 z<1.9 的整面，以及门洞上方 26.2 米以上那 1.8 米（终点房净高只有 4 米）
        Box(g, "Wall_W_S", new Vector3(54.1f, y0 + h * 0.5f, -1.1f), new Vector3(0.2f, h, 6f), matL3Wall);
        Box(g, "Wall_W_Up", new Vector3(54.1f, 27.1f, 5f), new Vector3(0.2f, 1.8f, 6.2f), matL3Wall);

        // ---------- 天花板：入口正上方留一个洞（绕回门的出口） ----------
        Box(g, "Ceil_S", new Vector3(69.95f, y0 + h + 0.1f, -1.6f), new Vector3(32.1f, 0.2f, 4.8f), matL3Wall);
        Box(g, "Ceil_N", new Vector3(69.95f, y0 + h + 0.1f, 5.6f), new Vector3(32.1f, 0.2f, 4.8f), matL3Wall);
        Box(g, "Ceil_W", new Vector3(54.75f, y0 + h + 0.1f, 2f), new Vector3(1.7f, 0.2f, 2.4f), matL3Wall);
        Box(g, "Ceil_E", new Vector3(72f, y0 + h + 0.1f, 2f), new Vector3(28f, 0.2f, 2.4f), matL3Wall);

        // ---------- 第三个洞：是真的洞，下面没有地板 ----------
        // 井壁一直做到 -6 米，玩家掉到 -4 米以下会被 PlayerController 送回存档点
        Box(g, "Shaft_W", new Vector3(76.7f, 8f, 2f), new Vector3(0.2f, 28f, 2.4f), matAccent);
        Box(g, "Shaft_E", new Vector3(79.3f, 8f, 2f), new Vector3(0.2f, 28f, 2.4f), matAccent);
        Box(g, "Shaft_S", new Vector3(78f, 8f, 0.7f), new Vector3(2.6f, 28f, 0.2f), matAccent);
        Box(g, "Shaft_N", new Vector3(78f, 8f, 3.3f), new Vector3(2.6f, 28f, 0.2f), matAccent);

        // ---------- 洞口的发光边框：三种颜色 ----------
        RimRing(g, "RimTrue", new Vector3(62f, y0 + 0.03f, 2f), matRim);
        RimRing(g, "RimLoop", new Vector3(70f, y0 + 0.03f, 2f), matRimAmber);
        RimRing(g, "RimFake", new Vector3(78f, y0 + 0.03f, 2f), matRimRed);
        RimRing(g, "RimLoopUp", new Vector3(56.8f, y0 + h - 0.03f, 2f), matRimAmber);

        // ---------- 第 1 对门：真出口（本关地板 → 第 4 关天花板） ----------
        var trueIn = PortalNode(g, "PortalL3_TrueIn", L3HoleTrue, -90f);
        var trueOut = PortalNode(g, "PortalL3_TrueOut", L4CeilIn, 90f);
        PortalPair(g, "L3True", trueIn, trueOut, PortalSize,
                   matScreenL3A, matScreenL3B,
                   AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL3True),
                   AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL3TrueBack),
                   mainCamera.transform);
        PlayerPortal(g, "PortalTeleport_L3True", trueIn, trueOut, PortalSize, mainCamera);

        // ---------- 第 2 对门：绕回入口（本关地板 → 本关入口上方天花板） ----------
        var loopIn = PortalNode(g, "PortalL3_LoopIn", L3HoleLoop, -90f);
        var loopOut = PortalNode(g, "PortalL3_LoopOut", L3LoopOut, 90f);
        PortalPair(g, "L3Loop", loopIn, loopOut, PortalSize,
                   matScreenL3C, matScreenL3D,
                   AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL3Loop),
                   AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL3LoopBack),
                   mainCamera.transform);
        PlayerPortal(g, "PortalTeleport_L3Loop", loopIn, loopOut, PortalSize, mainCamera);

        // ---------- 光 ----------
        PointLight(root, "L3Light_Entry", new Vector3(56.5f, 24.6f, 5.2f), new Color(1f, 0.92f, 0.80f), 2.0f, 16f);
        PointLight(root, "L3Light_True", new Vector3(62f, 24.6f, 2f), new Color(0.70f, 0.95f, 1f), 1.8f, 14f);
        PointLight(root, "L3Light_Loop", new Vector3(70f, 24.6f, 2f), new Color(1f, 0.85f, 0.60f), 1.8f, 14f);
        PointLight(root, "L3Light_Fake", new Vector3(78f, 24.6f, 2f), new Color(1f, 0.72f, 0.66f), 1.6f, 12f);
        PointLight(root, "L3Light_East", new Vector3(84f, 24.6f, 2f), new Color(0.85f, 0.90f, 1f), 1.4f, 14f);

        // ---------- 提示区 / 存档点 ----------
        var zones = new GameObject("Level3Zones").transform;
        zones.SetParent(root, false);

        Zone(zones, "Zone_L3_Entry", new Vector3(56.8f, 23.8f, 5.5f), new Vector3(4f, 3.6f, 3f),
             "【第三关】地板上三个洞，只有一个能往下走。\n蹲下来往洞里看 —— 门里映出来的，就是它通向的地方。", true);

        Zone(zones, "Zone_L3_True", new Vector3(62f, 23.4f, 2f), new Vector3(3.4f, 2.8f, 3.4f),
             "青色的这个：里面是一间暖色的屋子。");

        Zone(zones, "Zone_L3_Loop", new Vector3(70f, 23.4f, 2f), new Vector3(3.4f, 2.8f, 3.4f),
             "琥珀色的这个：往下看 —— 那不是你自己刚站过的平台吗。");

        Zone(zones, "Zone_L3_Fake", new Vector3(78f, 23.4f, 2f), new Vector3(3.4f, 2.8f, 3.4f),
             "红色这个框里什么都没有。跳下去是 28 米。");

        Box(g, "Arrow_1", new Vector3(60f, y0 + 0.011f, 5.6f), new Vector3(1.2f, 0.02f, 0.12f), matRim, false);
        Box(g, "Arrow_2", new Vector3(64f, y0 + 0.011f, 5.6f), new Vector3(1.2f, 0.02f, 0.12f), matRim, false);
    }

    // =============================================================
    // 第 4 关：四秒半
    //
    //   开关在西南角（地面），出口门在正东墙，直线 24.7 米 —— 跑过去 5.5 秒。
    //   门只开 4.5 秒，所以「跑」这条路本身是堵死的。
    //   开关旁边 6 米处有扇地板门，钻下去会从「门口正上方的天花板」掉出来：
    //   1.3 秒走到门、0.4 秒掉进去、1.2 秒落地、0.5 秒进门 —— 3.4 秒，够。
    //   谜题就是「把手里的时间折成距离」。
    // =============================================================
    static void BuildLevelFour(Transform root, Camera mainCamera)
    {
        var g = new GameObject("RoomF").transform;
        g.SetParent(root, false);

        const float h = 14f;      // 净高
        float fy = -0.1f;

        // ---------- 地板：开关旁边留一个 2.4×2.4 的洞（捷径门） ----------
        Box(g, "Floor_S", new Vector3(105f, fy, -7.6f), new Vector3(26f, 0.2f, 8.8f), matL4Floor);
        Box(g, "Floor_N", new Vector3(105f, fy, 5.6f), new Vector3(26f, 0.2f, 12.8f), matL4Floor);
        Box(g, "Floor_M1", new Vector3(92.4f, fy, -2f), new Vector3(0.8f, 0.2f, 2.4f), matL4Floor);
        Box(g, "Floor_M2", new Vector3(106.6f, fy, -2f), new Vector3(22.8f, 0.2f, 2.4f), matL4Floor);

        // ---------- 墙 ----------
        Box(g, "Wall_S", new Vector3(105f, h * 0.5f, -12.1f), new Vector3(26f, h, 0.2f), matL4Wall);
        Box(g, "Wall_N", new Vector3(105f, h * 0.5f, 12.1f), new Vector3(26f, h, 0.2f), matL4Wall);
        Box(g, "Wall_W", new Vector3(91.9f, h * 0.5f, 0f), new Vector3(0.2f, h, 24.4f), matL4Wall);

        // 东墙：z[-3.2,-0.8] × y[0,3] 是出口门洞
        Box(g, "Wall_E_S", new Vector3(118.1f, h * 0.5f, -7.65f), new Vector3(0.2f, h, 8.9f), matL4Wall);
        Box(g, "Wall_E_N", new Vector3(118.1f, h * 0.5f, 5.65f), new Vector3(0.2f, h, 12.9f), matL4Wall);
        Box(g, "Wall_E_Top", new Vector3(118.1f, 8.5f, -2f), new Vector3(0.2f, 11f, 2.4f), matL4Wall);

        // ---------- 天花板：两个洞（第 3 关的出口、通往门口的捷径出口） ----------
        Box(g, "Ceil_S", new Vector3(105f, h + 0.1f, -7.6f), new Vector3(26f, 0.2f, 8.8f), matL4Wall);
        Box(g, "Ceil_N", new Vector3(105f, h + 0.1f, 5.6f), new Vector3(26f, 0.2f, 12.8f), matL4Wall);
        Box(g, "Ceil_M1", new Vector3(95.4f, h + 0.1f, -2f), new Vector3(6.8f, 0.2f, 2.4f), matL4Wall);
        Box(g, "Ceil_M2", new Vector3(108f, h + 0.1f, -2f), new Vector3(13.6f, 0.2f, 2.4f), matL4Wall);
        Box(g, "Ceil_M3", new Vector3(117.6f, h + 0.1f, -2f), new Vector3(0.8f, 0.2f, 2.4f), matL4Wall);

        // ---------- 出口门洞：门框 + 门板 + 顶上的绿光条 ----------
        Box(g, "GateFrame_T", new Vector3(118f, 3.06f, -2f), new Vector3(0.26f, 0.16f, 2.7f), matGateFrame, false);
        Box(g, "GateFrame_S", new Vector3(118f, 1.5f, -3.32f), new Vector3(0.26f, 3f, 0.16f), matGateFrame, false);
        Box(g, "GateFrame_N", new Vector3(118f, 1.5f, -0.68f), new Vector3(0.26f, 3f, 0.16f), matGateFrame, false);
        var gatePanel = Box(g, "GatePanel", new Vector3(118f, 1.5f, -2f), new Vector3(0.12f, 2.9f, 2.4f), matGatePanel);
        Box(g, "GateGlow", new Vector3(118f, 2.96f, -2f), new Vector3(0.08f, 0.05f, 2.3f), matGateGlow, false);

        // ---------- 计时开关（盘子 + 指使门板的灯） ----------
        var swGo = new GameObject("TimedSwitch");
        swGo.transform.SetParent(g, false);
        swGo.transform.position = L4Plate;

        var swCol = swGo.AddComponent<BoxCollider>();
        swCol.isTrigger = true;
        swCol.center = new Vector3(0f, 0.5f, 0f);
        swCol.size = new Vector3(2.4f, 1.2f, 2.4f);

        var plate = Box(swGo.transform, "Plate", new Vector3(94f, 0.06f, -8f),
                        new Vector3(2.2f, 0.12f, 2.2f), matPlateIdle);
        Box(swGo.transform, "PlateBase", new Vector3(94f, 0.02f, -8f),
            new Vector3(2.5f, 0.04f, 2.5f), matAccent, false);

        var lampGo = new GameObject("SwitchLamp");
        lampGo.transform.SetParent(g, false);
        lampGo.transform.position = new Vector3(94f, 2.6f, -8f);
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
        RimRing(g, "RimShort", new Vector3(94f, 0.03f, -2f), matRimGreen);
        RimRing(g, "RimShortUp", new Vector3(116f, h - 0.03f, -2f), matRimGreen);

        var shortIn = PortalNode(g, "PortalL4_ShortIn", L4ShortIn, -90f);
        var shortOut = PortalNode(g, "PortalL4_ShortOut", L4ShortOut, 90f);
        PortalPair(g, "L4Short", shortIn, shortOut, PortalSize,
                   matScreenL4A, matScreenL4B,
                   AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL4Short),
                   AssetDatabase.LoadAssetAtPath<RenderTexture>(RtL4ShortBack),
                   mainCamera.transform);
        PlayerPortal(g, "PortalTeleport_L4Short", shortIn, shortOut, PortalSize, mainCamera);

        // ---------- 第 3 关掉下来的那个天花板门（对的，它没有别的功能） ----------
        RimRing(g, "RimL4In", new Vector3(100f, h - 0.03f, -2f), matRim);

        // ---------- 终点小间 ----------
        Box(g, "FinFloor", new Vector3(121f, -0.1f, 0f), new Vector3(6f, 0.2f, 8f), matL4Floor);
        Box(g, "FinCeil", new Vector3(121f, 4.1f, 0f), new Vector3(6f, 0.2f, 8f), matL4Wall);
        Box(g, "Fin_E", new Vector3(124.1f, 2f, 0f), new Vector3(0.2f, 4f, 8f), matL4Wall);
        Box(g, "Fin_N", new Vector3(121f, 2f, 4.1f), new Vector3(6f, 4f, 0.2f), matL4Wall);
        Box(g, "Fin_S", new Vector3(121f, 2f, -4.1f), new Vector3(6f, 4f, 0.2f), matL4Wall);

        var exitGo = new GameObject("Level4Exit");
        exitGo.transform.SetParent(g, false);
        exitGo.transform.position = new Vector3(121f, 1.4f, 0f);
        var exitCol = exitGo.AddComponent<BoxCollider>();
        exitCol.isTrigger = true;
        exitCol.size = new Vector3(5f, 2.8f, 6f);
        var exit = exitGo.AddComponent<LevelExit>();
        exit.message = "第四关完成 —— 你没有跑，你是被门送过去的。\n五关到此为止。";

        // ---------- 光 ----------
        PointLight(root, "L4Light_In", new Vector3(100f, 5f, -2f), new Color(1f, 0.92f, 0.82f), 2.6f, 26f);
        PointLight(root, "L4Light_Switch", new Vector3(94f, 3.2f, -8f), new Color(1f, 0.88f, 0.70f), 1.8f, 16f);
        PointLight(root, "L4Light_Mid", new Vector3(105f, 6f, 0f), new Color(0.86f, 0.92f, 1f), 2.6f, 34f);
        PointLight(root, "L4Light_Gate", new Vector3(115f, 4f, -2f), new Color(0.75f, 1f, 0.86f), 2.2f, 18f);
        PointLight(root, "L4Light_Finish", new Vector3(121f, 3f, 0f), new Color(0.75f, 1f, 0.85f), 1.8f, 12f);

        // ---------- 提示区 / 存档点 ----------
        var zones = new GameObject("Level4Zones").transform;
        zones.SetParent(root, false);

        Zone(zones, "Zone_L4_Entry", new Vector3(100f, 1.8f, -2f), new Vector3(7f, 3.6f, 6f),
             "【第四关】开关只把门开 4.5 秒，从开关跑到门要 5.5 秒。\n所以别跑 —— 让门替你跑。", true);

        Zone(zones, "Zone_L4_Switch", new Vector3(94f, 1.5f, -8f), new Vector3(4f, 3f, 4f),
             "踩一下就行，不用一直站着。");

        Zone(zones, "Zone_L4_Hole", new Vector3(94f, 1.5f, -2f), new Vector3(4f, 3f, 4f),
             "绿框这扇门，出口在门口正上方的天花板。");

        Zone(zones, "Zone_L4_Gate", new Vector3(116.6f, 1.5f, -2f), new Vector3(3f, 3f, 3.4f),
             "门开着的时候走进去。");
    }

    // =============================================================
    // 小工具（第 3、4 关专用）
    // =============================================================
    /// <summary>造一个门节点：-90 = 地板门（法线朝上），+90 = 天花板门（法线朝下）。</summary>
    static Transform PortalNode(Transform parent, string name, Vector3 pos, float pitchDeg)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(pitchDeg, 0f, 0f);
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
