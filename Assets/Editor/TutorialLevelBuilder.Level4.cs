using UnityEditor;
using UnityEngine;

/// <summary>
/// 第四关「借光」：
/// 一条水平光从西墙射向东墙，被地上的箱子挡住；把箱子搬走，光穿进东墙的门 A，
/// 从北墙的门 B 出来往南打，命中接收器，出口门板收进地板。
/// 出口在 1.75 米高的平台上 —— 光能过去，人跳不上去，得把那个箱子搬到台下当台阶。
/// </summary>
partial class TutorialLevelBuilder
{
    // 房间：x[86,112] z[-14,14]，地面 22，净高 14
    static readonly Vector3 L4Origin = new Vector3(86f, 22f, -14f);
    const float L4Y = 22f;
    const float L4H = 14f;

    // 光轴：离地 0.55，比 0.68 的箱子矮，所以箱子能挡住
    const float L4BeamY = 22.55f;
    const float L4BeamZ = -6f;

    static Material matL4Floor, matL4Wall, matL4Beam, matL4Emit, matRecIdle, matRecActive;
    static Material matScreenL4A, matScreenL4B;
    static RenderTexture rtL4A, rtL4B;

    const string RtL4A = "Assets/Level4/RT_L4_A.renderTexture";
    const string RtL4B = "Assets/Level4/RT_L4_B.renderTexture";

    static void PrepareLevelFourAssets()
    {
        matL4Floor = Mat("Mat_Level4Floor", new Color(0.20f, 0.24f, 0.31f), 0.22f);
        matL4Wall = Mat("Mat_Level4Wall", new Color(0.28f, 0.32f, 0.40f), 0.16f);
        matL4Beam = LineMat("Mat_Beam_L4", Color.white);
        matL4Emit = UnlitMat("Mat_Emitter_L4", new Color(0.55f, 1f, 0.95f));
        matRecIdle = UnlitMat("Mat_Recv_L4_Idle", new Color(1f, 0.40f, 0.30f));
        matRecActive = UnlitMat("Mat_Recv_L4_Active", new Color(0.35f, 1f, 0.70f));

        rtL4A = SmallRT(RtL4A, "RT_L4_A");
        rtL4B = SmallRT(RtL4B, "RT_L4_B");
        matScreenL4A = ScreenMat("Mat_PortalScreen_L4A", rtL4A, new Color(0.86f, 1f, 0.96f), 0.14f);
        matScreenL4B = ScreenMat("Mat_PortalScreen_L4B", rtL4B, new Color(0.86f, 1f, 0.96f), 0.14f);
    }

    static void BuildLevelFour(Transform root, Camera mainCamera)
    {
        var g = new GameObject("RoomG").transform;
        g.SetParent(root, false);

        float fy = L4Y - 0.1f;

        // ---------- 壳 ----------
        Box(g, "L4Floor", new Vector3(99f, fy, 0f), new Vector3(26f, 0.2f, 28f), matL4Floor);
        Box(g, "L4Ceil", new Vector3(99f, L4Y + L4H + 0.1f, 0f), new Vector3(26f, 0.2f, 28f), matL4Wall);

        // 西墙 x=86.3（往里挪 0.1，避开第三关终点小间的 Fin_E，不然两层墙面重合会闪）
        // 门洞 z[-4,0] y[22,25]，其余（y[25,26] 和 y[26,36]）分别由 Fin_E_Top 和这块补上
        Box(g, "L4_W_S", new Vector3(86.3f, L4Y + 7f, -9f), new Vector3(0.2f, L4H, 10f), matL4Wall);
        Box(g, "L4_W_N", new Vector3(86.3f, L4Y + 7f, 9f), new Vector3(0.2f, L4H, 10f), matL4Wall);
        Box(g, "L4_W_Top", new Vector3(86.3f, L4Y + 9f, -2f), new Vector3(0.2f, 10f, 4f), matL4Wall);

        // 东墙 x=112.1：门 A 洞 z[-7.2,-4.8] y[22,24.4]；出口门洞 z[2,5] y[23.75,26.75]
        Box(g, "L4_E_0", new Vector3(112.1f, L4Y + 7f, -10.6f), new Vector3(0.2f, L4H, 6.8f), matL4Wall);
        Box(g, "L4_E_1", new Vector3(112.1f, L4Y + 7f, -1.4f), new Vector3(0.2f, L4H, 6.8f), matL4Wall);
        Box(g, "L4_E_2", new Vector3(112.1f, L4Y + 7f, 9.5f), new Vector3(0.2f, L4H, 9f), matL4Wall);
        Box(g, "L4_E_A_Top", new Vector3(112.1f, L4Y + 8.2f, -6f), new Vector3(0.2f, 11.6f, 2.4f), matL4Wall);
        Box(g, "L4_E_Gate_Sill", new Vector3(112.1f, L4Y + 0.875f, 3.5f), new Vector3(0.2f, 1.75f, 3f), matL4Wall);
        Box(g, "L4_E_Gate_Top", new Vector3(112.1f, L4Y + 9.375f, 3.5f), new Vector3(0.2f, 9.25f, 3f), matL4Wall);

        // 北墙 z=14.1：门 B 洞 x[98.8,101.2] y[22,24.4]
        Box(g, "L4_N_W", new Vector3(92.4f, L4Y + 7f, 14.1f), new Vector3(12.8f, L4H, 0.2f), matL4Wall);
        Box(g, "L4_N_E", new Vector3(106.6f, L4Y + 7f, 14.1f), new Vector3(10.8f, L4H, 0.2f), matL4Wall);
        Box(g, "L4_N_B_Top", new Vector3(100f, L4Y + 8.2f, 14.1f), new Vector3(2.4f, 11.6f, 0.2f), matL4Wall);

        // 南墙实心
        Box(g, "L4_S", new Vector3(99f, L4Y + 7f, -14.1f), new Vector3(26f, L4H, 0.2f), matL4Wall);

        // ---------- 发射器 ----------
        Box(g, "L4_Emitter", new Vector3(86.6f, L4BeamY, L4BeamZ), new Vector3(0.3f, 0.3f, 0.3f), matL4Emit, false);

        // ---------- 两扇门：A 在东墙，B 在北墙 ----------
        var portalA = PortalNode(g, "PortalL4_A", new Vector3(112f, L4Y + 1.2f, L4BeamZ), 0f, -90f);
        var portalB = PortalNode(g, "PortalL4_B", new Vector3(100f, L4Y + 1.2f, 14f), 0f, 180f);

        PortalPair(g, "L4", portalA, portalB, PortalSize,
                   matScreenL4A, matScreenL4B, rtL4A, rtL4B, mainCamera.transform);
        PlayerPortal(g, "PortalTeleport_L4", portalA, portalB, PortalSize, mainCamera);

        DoorRim(g, "RimL4_A", new Vector3(111.96f, L4Y + 1.2f, L4BeamZ), false, matRim);
        DoorRim(g, "RimL4_B", new Vector3(100f, L4Y + 1.2f, 13.96f), true, matRim);

        // ---------- 接收器 + 出口门 ----------
        var gatePanel = Box(g, "GatePanel_L4", new Vector3(112.1f, L4Y + 3.25f, 3.5f),
                            new Vector3(0.12f, 2.9f, 2.8f), matGatePanel);
        var gateGlow = Box(g, "GateGlow_L4", new Vector3(112.02f, L4Y + 3.25f, 3.5f),
                           new Vector3(0.02f, 0.12f, 2.8f), matGateGlow, false);
        gateGlow.transform.SetParent(gatePanel.transform, true);   // 跟着门板一起沉下去
        Box(g, "GateFrameL4_S", new Vector3(112.05f, L4Y + 4.75f, 1.85f), new Vector3(0.2f, 0.2f, 0.3f), matGateFrame, false);
        Box(g, "GateFrameL4_N", new Vector3(112.05f, L4Y + 4.75f, 5.15f), new Vector3(0.2f, 0.2f, 0.3f), matGateFrame, false);

        var recGo = new GameObject("BeamReceiver_L4");
        recGo.transform.SetParent(g, false);
        recGo.transform.position = new Vector3(100f, L4BeamY, -13.7f);

        var recCol = recGo.AddComponent<BoxCollider>();
        recCol.size = new Vector3(0.7f, 0.7f, 0.4f);
        recCol.isTrigger = true;

        var lens = Box(g, "ReceiverLens_L4", new Vector3(100f, L4BeamY, -13.45f),
                       new Vector3(0.55f, 0.55f, 0.08f), matRecIdle, false);

        var lampGo = new GameObject("ReceiverLamp_L4");
        lampGo.transform.SetParent(g, false);
        lampGo.transform.position = new Vector3(100f, L4Y + 1.9f, -13.6f);
        var lamp = lampGo.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.range = 4f;
        lamp.intensity = 1.2f;
        lamp.shadows = LightShadows.None;

        var rec = recGo.AddComponent<BeamReceiver>();
        rec.gatePanel = gatePanel.transform;
        rec.gateSlide = -3f;
        rec.lens = lens.GetComponent<Renderer>();
        rec.idleMaterial = matRecIdle;
        rec.activeMaterial = matRecActive;
        rec.indicator = lamp;

        // ---------- 光束 ----------
        var beamGo = new GameObject("BeamL4");
        beamGo.transform.SetParent(g, false);
        var lr = beamGo.AddComponent<LineRenderer>();
        lr.sharedMaterial = matL4Beam;
        lr.widthMultiplier = 0.07f;

        var beam = beamGo.AddComponent<BeamSystem>();
        beam.origin = new Vector3(86.8f, L4BeamY, L4BeamZ);
        beam.direction = Vector3.right;
        beam.maxDistance = 220f;
        beam.maxSegments = 4;
        beam.portalA = portalA;
        beam.portalB = portalB;
        beam.portalSize = PortalSize;
        beam.receiver = rec;

        // ---------- 挡光的箱子 ----------
        var crate = Box(g, "Crate_L4", new Vector3(92f, L4Y + 0.34f, L4BeamZ),
                        new Vector3(0.68f, 0.68f, 0.68f), matCrate);
        var rb = crate.AddComponent<Rigidbody>();
        rb.mass = 6f;
        rb.drag = 1.2f;
        rb.angularDrag = 1.2f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.None;

        var carry = crate.AddComponent<Carryable>();
        carry.body = rb;
        carry.returnDelay = 2.5f;
        carry.returnMinX = 9999f;      // 第一关那套自动回收范围在这里不适用，关掉
        carry.returnMaxX = -9999f;

        // ---------- 1.75 米高的出口平台 ----------
        Box(g, "L4_Platform", new Vector3(110.5f, L4Y + 0.875f, 3.5f),
            new Vector3(3f, 1.75f, 5f), matL4Wall);
        // 平台台阶边缘做一条亮边，让人一眼看出"这里差一点点"
        Box(g, "L4_PlatformEdge", new Vector3(109.05f, L4Y + 1.72f, 3.5f),
            new Vector3(0.12f, 0.06f, 5f), matRim, false);

        // ---------- 平台后面的终点小间 ----------
        Box(g, "FinL4Floor", new Vector3(115f, L4Y + 1.65f, 3.5f), new Vector3(6f, 0.2f, 5f), matL4Floor);
        Box(g, "FinL4Ceil", new Vector3(115f, L4Y + 4.85f, 3.5f), new Vector3(6f, 0.2f, 5f), matL4Wall);
        Box(g, "FinL4_E", new Vector3(118.1f, L4Y + 3.25f, 3.5f), new Vector3(0.2f, 3f, 5f), matL4Wall);
        Box(g, "FinL4_N", new Vector3(115f, L4Y + 3.25f, 6.1f), new Vector3(6f, 3f, 0.2f), matL4Wall);
        Box(g, "FinL4_S", new Vector3(115f, L4Y + 3.25f, 0.9f), new Vector3(6f, 3f, 0.2f), matL4Wall);

        var exitGo = new GameObject("Level4Exit");
        exitGo.transform.SetParent(g, false);
        exitGo.transform.position = new Vector3(115.6f, L4Y + 3.1f, 3.5f);
        var exitCol = exitGo.AddComponent<BoxCollider>();
        exitCol.isTrigger = true;
        exitCol.size = new Vector3(3f, 2f, 4f);
        var exit = exitGo.AddComponent<LevelExit>();
        exit.message = "第四关完成 —— 光替你走了那条你走不了的路。";

        // ---------- 提示 ----------
        Zone(g, "Zone_L4_Entry", new Vector3(89f, L4Y + 1.6f, -2f), new Vector3(4f, 3.2f, 6f),
             "【第四关】搬走挡光的箱子，让光自己走过去。", true);
        Zone(g, "Zone_L4_Crate", new Vector3(92f, L4Y + 1.3f, L4BeamZ), new Vector3(3f, 2.6f, 3f),
             "光被这个箱子挡住了。按 E 把它抱起来。");
        Zone(g, "Zone_L4_Recv", new Vector3(100f, L4Y + 1.3f, -11f), new Vector3(4f, 2.6f, 4f),
             "光从北墙那扇门里出来，正打在接收器上。");
        Zone(g, "Zone_L4_Plat", new Vector3(108f, L4Y + 1.5f, 3.5f), new Vector3(3f, 3f, 4f),
             "门开在 1.75 米高，你跳不上去 —— 把箱子搬到平台下面当台阶。");

        // ---------- 灯 ----------
        PointLight(g, "L4Light_Entry", new Vector3(90f, L4Y + 4f, -2f), new Color(0.75f, 0.85f, 1f, 1f), 1.1f, 14f);
        PointLight(g, "L4Light_Mid", new Vector3(100f, L4Y + 5f, 0f), new Color(0.85f, 0.9f, 1f, 1f), 1.0f, 18f);
        PointLight(g, "L4Light_Gate", new Vector3(109f, L4Y + 4f, 3.5f), new Color(1f, 0.95f, 0.85f, 1f), 1.2f, 12f);
        PointLight(g, "L4Light_Finish", new Vector3(115.5f, L4Y + 4.4f, 3.5f), new Color(0.85f, 0.95f, 1f, 1f), 1.6f, 8f);
    }

    /// <summary>
    /// 给 LineRenderer 用的材质。必须用会读顶点色的着色器（Sprites/Default），
    /// 否则 startColor / endColor 设了也不生效，光被挡住时变不了红。
    /// </summary>
    static Material LineMat(string name, Color c)
    {
        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        var m = new Material(shader);
        m.name = name;
        m.SetColor("_Color", c);
        string path = MatDir + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// <summary>
    /// 竖直门面上贴一圈发光条。widthAlongX = true 表示门宽沿 X（门开在朝 Z 的墙上），
    /// false 表示门宽沿 Z（门开在朝 X 的墙上）。
    /// </summary>
    static void DoorRim(Transform parent, string prefix, Vector3 c, bool widthAlongX, Material m)
    {
        const float half = 1.2f;
        const float bar = 0.14f;
        const float th = 0.05f;

        float yT = c.y + half + bar * 0.5f;
        float yB = c.y - half - bar * 0.5f;
        float span = half * 2f + bar * 2f;

        if (widthAlongX)
        {
            Box(parent, prefix + "_T", new Vector3(c.x, yT, c.z), new Vector3(span, bar, th), m, false);
            Box(parent, prefix + "_B", new Vector3(c.x, yB, c.z), new Vector3(span, bar, th), m, false);
            Box(parent, prefix + "_L", new Vector3(c.x - half - bar * 0.5f, c.y, c.z), new Vector3(bar, half * 2f, th), m, false);
            Box(parent, prefix + "_R", new Vector3(c.x + half + bar * 0.5f, c.y, c.z), new Vector3(bar, half * 2f, th), m, false);
        }
        else
        {
            Box(parent, prefix + "_T", new Vector3(c.x, yT, c.z), new Vector3(th, bar, span), m, false);
            Box(parent, prefix + "_B", new Vector3(c.x, yB, c.z), new Vector3(th, bar, span), m, false);
            Box(parent, prefix + "_L", new Vector3(c.x, c.y, c.z - half - bar * 0.5f), new Vector3(th, half * 2f, bar), m, false);
            Box(parent, prefix + "_R", new Vector3(c.x, c.y, c.z + half + bar * 0.5f), new Vector3(th, half * 2f, bar), m, false);
        }
    }
}
