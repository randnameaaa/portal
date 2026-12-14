using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 离线截图 + 传送门映射自检，用于在不打开编辑器窗口的情况下验证关卡。
/// 生成到 Screenshots/ 目录。
/// </summary>
public class CaptureScreens
{
    const string ScenePath = "Assets/Scenes/Level01_Tutorial.unity";
    const string OutDir = "Screenshots";
    const int W = 1280, H = 720;

    struct Pose
    {
        public string name;
        public Vector3 pos;
        public Vector3 euler;
        public Pose(string n, Vector3 p, Vector3 e) { name = n; pos = p; euler = e; }
    }

    public static void CaptureBatch()
    {
        try
        {
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(ScenePath);

            var player = GameObject.Find("Player").transform;
            var mainCam = GameObject.Find("Main Camera").GetComponent<Camera>();

            // 让角色先摆到起点，避免 HUD/物体位置相关的初始化问题
            var poses = new Pose[]
            {
                new Pose("01_start",              new Vector3(0f, 1.7f, -1.0f),  new Vector3(0f, 0f, 0f)),
                new Pose("02_step",               new Vector3(0f, 1.7f, 4.5f),   new Vector3(0f, 0f, 0f)),
                new Pose("03_gap",                new Vector3(0f, 1.7f, 10.0f),  new Vector3(10f, 0f, 0f)),
                new Pose("04_chamber_hole_far",   new Vector3(0f, 1.7f, 19.2f),  new Vector3(18f, 0f, 0f)),
                new Pose("05_hole_look_down",     new Vector3(0f, 1.7f, 21.2f),  new Vector3(55f, 0f, 0f)),
                new Pose("06_glass_view",         new Vector3(-1.2f, 1.7f, 23.0f), new Vector3(-18f, 90f, 0f)),
                new Pose("10_glass_grazing",      new Vector3(2.4f, 1.7f, 21.0f),  new Vector3(-6f, 25f, 0f)),
                new Pose("07_roomB_ceiling",      new Vector3(7.5f, 1.7f, 26.0f), new Vector3(-45f, 0f, 0f)),
                new Pose("08_roomB_floor",        new Vector3(6.0f, 1.7f, 26.5f), new Vector3(12f, -30f, 0f)),
                new Pose("09_back_to_chamber",    new Vector3(7.5f, 5.0f, 24.0f), new Vector3(-15f, 180f, 0f)),
                new Pose("11_l1_entry",           new Vector3(16.8f, 1.7f, 24.0f), new Vector3(0f, 90f, 0f)),
                new Pose("12_l1_portal",          new Vector3(20.5f, 1.7f, 27.4f), new Vector3(40f, 180f, 0f)),
                new Pose("13_l1_portal_close",    new Vector3(20.5f, 1.3f, 25.8f), new Vector3(55f, 180f, 0f)),
                new Pose("14_l1_ceiling",         new Vector3(19.6f, 1.7f, 24.0f), new Vector3(-38f, 90f, 0f)),
                new Pose("15_l1_glass",           new Vector3(21.6f, 1.7f, 24.0f), new Vector3(0f, 90f, 0f)),
                new Pose("16_l1_crate",           new Vector3(17.8f, 1.7f, 24.6f), new Vector3(32f, 180f, 0f)),
                new Pose("17_l1_button_area",     new Vector3(25.0f, 1.7f, 28.0f), new Vector3(24f, 180f, 0f)),
                new Pose("18_l1_gate",            new Vector3(19.0f, 1.7f, 22.0f), new Vector3(12f, 180f, 0f)),
                new Pose("19_l2_entry",           new Vector3(18.0f, 1.7f, 16.0f), new Vector3(-8f, 135f, 0f)),
                new Pose("20_l2_portals",         new Vector3(27.0f, 1.7f, 13.0f), new Vector3(22f, 115f, 0f)),
                new Pose("21_l2_shaft_up",        new Vector3(30.5f, 1.2f, 10.2f), new Vector3(-72f, 180f, 0f)),
                new Pose("22_l2_launch_pad",      new Vector3(33.5f, 1.7f, 11.0f), new Vector3(24f, 145f, 0f)),
                new Pose("23_l2_shaft_wide",      new Vector3(24.0f, 1.7f, 2.0f),  new Vector3(10f, 62f, 0f)),
                new Pose("24_l2_exit_ledge",      new Vector3(44.0f, 23.7f, 6.0f), new Vector3(2f, 90f, 0f)),
                new Pose("25_l2_look_down_shaft", new Vector3(30.0f, 30.0f, 6.0f), new Vector3(78f, 0f, 0f)),
                new Pose("26_l1_gate_open",       new Vector3(19.0f, 1.7f, 20.8f), new Vector3(2f, 180f, 0f)),
                new Pose("27_l2_look_back",       new Vector3(19.0f, 1.7f, 15.2f), new Vector3(2f, 0f, 0f)),
                // ---- 第三关「四秒半」 ----
                new Pose("28_l3_entry",           new Vector3(55.2f, 23.7f, 5.5f), new Vector3(6f, 117f, 0f)),
                new Pose("29_l3_overview",        new Vector3(78.0f, 25.0f, 9.0f), new Vector3(6f, 234f, 0f)),
                new Pose("30_l3_switch",          new Vector3(58.0f, 23.8f, -5.0f), new Vector3(27f, 214f, 0f)),
                new Pose("31_l3_gate",            new Vector3(75.0f, 23.7f, -2.0f), new Vector3(0f, 90f, 0f)),
                new Pose("32_l3_shortcut",        new Vector3(58.0f, 23.7f, 2.0f), new Vector3(21f, 207f, 0f)),
                new Pose("33_l3_ceiling",         new Vector3(77.6f, 23.0f, -2.0f), new Vector3(-78f, 90f, 0f)),
                // ---- 第 4 关 ----
                new Pose("34_l4_entry",           new Vector3(87.2f, 23.7f, -2.0f), new Vector3(4f, 96f, 0f)),
                new Pose("35_l4_beam",            new Vector3(89.5f, 23.2f, -11.5f), new Vector3(-3f, 40f, 0f)),
                new Pose("36_l4_receiver",        new Vector3(103.0f, 23.6f, -7.0f), new Vector3(8f, 205f, 0f)),
                new Pose("37_l4_platform",        new Vector3(106.5f, 23.7f, 3.5f), new Vector3(-6f, 90f, 0f)),
                new Pose("38_l4_overview",        new Vector3(96.0f, 26.0f, 6.0f), new Vector3(16f, 128f, 0f)),
            };

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);

            foreach (var pose in poses)
            {
                float feetY = pose.pos.y > 5f ? pose.pos.y - 1.6f : 0.1f;
                player.position = new Vector3(pose.pos.x, feetY, pose.pos.z);
                mainCam.transform.position = pose.pos;
                mainCam.transform.rotation = Quaternion.Euler(pose.euler);

                // 拍"门开着"的机位时，手动把门板按下去（编辑器里 ButtonPlate 的动画不跑）
                // 注意：第 4 关也有一块同名 GatePanel，必须只动第 1 关那块（z≈18）
                var panel = FindL1GatePanel();
                if (pose.name == "26_l1_gate_open" || pose.name == "27_l2_look_back")
                {
                    if (panel != null) panel.position = new Vector3(19f, -1.5f, 18.03f);
                }
                else
                {
                    if (panel != null) panel.position = new Vector3(19f, 1.5f, 18.03f);
                }

                // 第 4 关：按机位摆好箱子，让光一会儿被挡、一会儿打穿门打到接收器
                SetupL4Beam(pose.name);

                // 手动驱动门后相机的同步（编辑器非运行状态下 LateUpdate 不跑）
                foreach (var sync in Object.FindObjectsOfType<PortalCameraSync>())
                    sync.UpdatePortal();

                // 先渲染门后相机（它们自己有 targetTexture）
                foreach (var sync in Object.FindObjectsOfType<PortalCameraSync>())
                    if (sync.portalCamera != null) sync.portalCamera.Render();

                if (pose.name == "13_l1_portal_close" || pose.name == "14_l1_ceiling" || pose.name == "17_l1_button_area")
                {
                    foreach (var sync in Object.FindObjectsOfType<PortalCameraSync>())
                    {
                        var t = sync.portalCamera.transform;
                        Debug.LogFormat("[CamPose] {0} / {1}: pos={2} euler={3} fwd={4} size={5}",
                            pose.name, sync.name, t.position, t.eulerAngles, t.forward, sync.portalSize);
                    }
                }

                // 把门后相机的 RT 也导出，方便区分是相机还是屏幕的问题
                if (pose.name == "05_hole_look_down" || pose.name == "13_l1_portal_close" || pose.name == "14_l1_ceiling")
                {
                    foreach (var sync in Object.FindObjectsOfType<PortalCameraSync>())
                    {
                        if (sync.portalCamera == null || sync.portalCamera.targetTexture == null) continue;
                        var rt2 = sync.portalCamera.targetTexture;
                        var texRt = new Texture2D(rt2.width, rt2.height, TextureFormat.RGB24, false);
                        RenderTexture.active = rt2;
                        texRt.ReadPixels(new Rect(0, 0, rt2.width, rt2.height), 0, 0);
                        texRt.Apply();
                        RenderTexture.active = null;
                        File.WriteAllBytes(Path.Combine(OutDir, "debug_" + pose.name + "_" + sync.name + ".png"), texRt.EncodeToPNG());
                        Object.DestroyImmediate(texRt);
                    }
                }

                mainCam.targetTexture = rt;
                mainCam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                mainCam.targetTexture = null;

                File.WriteAllBytes(Path.Combine(OutDir, pose.name + ".png"), tex.EncodeToPNG());
                Debug.Log("[CaptureScreens] " + pose.name);
            }

            // ---------- 传送门映射自检 ----------
            var a = GameObject.Find("PortalA_Floor").transform;
            var b = GameObject.Find("PortalB_Ceiling").transform;
            Matrix4x4 m = b.localToWorldMatrix
                        * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f))
                        * a.worldToLocalMatrix;

            Vector3 feetAtEntry = new Vector3(0f, -1.6f, 23f);       // 眼睛跨过门面时脚的位置
            Vector3 mapped = m.MultiplyPoint3x4(feetAtEntry);
            Quaternion rot = m.rotation * Quaternion.Euler(0f, 0f, 0f);
            Vector3 vy = m.rotation * new Vector3(0f, -6f, 0f);
            Debug.LogFormat("[PortalCheck] 入口脚位 {0} -> 出口 {1}, 出口速度 {2}, 出口 yaw {3}",
                feetAtEntry, mapped + b.forward * 0.4f, vy, rot.eulerAngles.y);

            // ---------- 第一关：箱子穿地板传送门的映射自检 ----------
            var a2 = GameObject.Find("PortalA2_Floor").transform;
            var b2 = GameObject.Find("PortalB2_Ceiling").transform;
            Matrix4x4 m2 = b2.localToWorldMatrix
                         * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f))
                         * a2.worldToLocalMatrix;

            Vector3 crateIn = new Vector3(20.5f, 0f, 24f);
            Vector3 crateOut = m2.MultiplyPoint3x4(crateIn) + b2.forward * 0.3f;
            Vector3 crateVel = m2.rotation * new Vector3(0f, -6f, 0f);
            Debug.LogFormat("[PortalCheck2] 箱子穿门点 {0} -> 出口 {1}, 出口速度 {2}",
                crateIn, crateOut, crateVel);

            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[CaptureScreens] 失败：" + e);
            EditorApplication.Exit(1);
        }
    }

    /// <summary>
    /// 场上有两块同名的 GatePanel（第 1 关出口门、第 4 关计时门），按位置只取第 1 关那块。
    /// </summary>
    private static Transform FindL1GatePanel()
    {
        foreach (var t in Object.FindObjectsOfType<Transform>())
            if (t.name == "GatePanel" && t.position.z < 20.5f) return t;
        return null;
    }

    /// <summary>
    /// 第 4 关截图前的摆位：箱子挡在光路上 / 搬开，门板关着 / 缩进地板，
    /// 然后手动驱动一次光束（非运行状态 Update 不跑）。
    /// </summary>
    private static void SetupL4Beam(string poseName)
    {
        bool through = poseName == "36_l4_receiver" || poseName == "37_l4_platform" || poseName == "38_l4_overview";

        var crate = GameObject.Find("Crate_L4");
        if (crate != null)
        {
            var rb = crate.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            crate.transform.position = through ? new Vector3(92f, 22.34f, 0f)
                                               : new Vector3(92f, 22.34f, -6f);
        }

        var gpanel = GameObject.Find("GatePanel_L4");
        if (gpanel != null)
            gpanel.transform.position = through ? new Vector3(112.1f, 22.25f, 3.5f)
                                                : new Vector3(112.1f, 25.25f, 3.5f);

        Physics.SyncTransforms();

        var beam = Object.FindObjectOfType<BeamSystem>();
        if (beam != null) beam.Refresh();

        // 编辑器里 BeamReceiver.Update 不跑，透镜材质得手动换
        var recv = Object.FindObjectOfType<BeamReceiver>();
        if (recv != null && recv.lens != null)
            recv.lens.sharedMaterial = through ? recv.activeMaterial : recv.idleMaterial;
    }
}
