using UnityEngine;

[RequireComponent(typeof(Camera))]
public class PortalCameraSync : MonoBehaviour
{
    [Header("引用")]
    public Transform playerCamera;   // Main Camera 的 Transform
    public Transform portalA;        // 玩家走进去的那扇门
    public Transform portalB;        // 出来的那扇门
    public Camera portalCamera;      // 本物体上的 Camera

    [Header("门的尺寸（米）")]
    public Vector2 portalSize = new Vector2(3f, 2.5f);

    [Header("近平面斜裁剪")]
    public bool useObliqueClipping = true;
    // 只用于构造基础视锥；真正的近平面会被推到门平面上
    public float frustumNear = 0.05f;
    // 把裁剪平面往相机方向挪一点点，避免和墙面在同一个平面上打架（z-fighting）
    public float clipPlaneOffset = 0.01f;

    [Header("屏幕（门上的 Quad）")]
    public Renderer screen;

    private readonly Vector3[] corners = new Vector3[4];
    private MaterialPropertyBlock mpb;

    // 相机空间 = 缩放 (1,1,-1) 后的 worldToLocal（Unity 投影矩阵约定：-z 朝前）
    private static readonly Matrix4x4 ZFlip = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));

    void Start()
    {
        mpb = new MaterialPropertyBlock();
        // 让门后相机在主相机之前渲染，
        // 否则主相机可能在同一帧里读到「正在被写入」的 RenderTexture → 画面闪烁
        if (portalCamera != null)
            portalCamera.depth = -10f;
    }

    void LateUpdate()
    {
        UpdatePortal();
    }

    /// <summary>
    /// 每帧同步门后相机的位姿、投影和屏幕的 VP 矩阵。
    /// 抽成 public 方法是为了让离线截图/自检脚本能直接驱动它（编辑器非运行状态下 LateUpdate 不会自动跑）。
    /// </summary>
    public void UpdatePortal()
    {
        if (playerCamera == null || portalA == null || portalB == null || portalCamera == null)
            return;

        // ===================== 1. 位置与旋转 =====================
        Matrix4x4 m = portalB.localToWorldMatrix
                    * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f))
                    * portalA.worldToLocalMatrix;

        transform.SetPositionAndRotation(
            m.MultiplyPoint3x4(playerCamera.position),
            m.rotation * playerCamera.rotation
        );

        // ===================== 2. 基础视锥（不对称投影） =====================
        float near = frustumNear;
        float halfW = portalSize.x * 0.5f;
        float halfH = portalSize.y * 0.5f;

        corners[0] = portalB.TransformPoint(new Vector3(-halfW, -halfH, 0f));
        corners[1] = portalB.TransformPoint(new Vector3( halfW, -halfH, 0f));
        corners[2] = portalB.TransformPoint(new Vector3(-halfW,  halfH, 0f));
        corners[3] = portalB.TransformPoint(new Vector3( halfW,  halfH, 0f));

        // 自己算视空间矩阵，避免 worldToCameraMatrix 可能滞后一帧
        Matrix4x4 worldToView = transform.worldToLocalMatrix;

        float left = float.MaxValue,  right  = float.MinValue;
        float bottom = float.MaxValue, top   = float.MinValue;

        for (int i = 0; i < 4; i++)
        {
            Vector3 v = worldToView.MultiplyPoint3x4(corners[i]);

            // 相机已经贴到/越过门平面：沿用上一帧的投影，避免画面突然跳变
            if (v.z < near)
                return;

            Vector3 p = v * (near / v.z);   // 相似三角形

            left   = Mathf.Min(left,   p.x);
            right  = Mathf.Max(right,  p.x);
            bottom = Mathf.Min(bottom, p.y);
            top    = Mathf.Max(top,    p.y);
        }

        Matrix4x4 proj = Matrix4x4.Frustum(left, right, bottom, top, near, portalCamera.farClipPlane);

        // ===================== 3. 斜裁剪 =====================
        if (useObliqueClipping)
            proj = MakeOblique(proj, ZFlip * worldToView);

        portalCamera.projectionMatrix = proj;

        // ===================== 4. 把 VP 矩阵传给屏幕 shader =====================
        // 屏幕上每个像素都用这个矩阵反投影，所以从任何角度看都是"窗户"而不是"贴图"
        if (screen != null)
        {
            Matrix4x4 gpuProj = GL.GetGPUProjectionMatrix(proj, true);
            Matrix4x4 worldToCam = ZFlip * transform.worldToLocalMatrix;
            // 屏幕上的点在世界空间（A 这一侧），必须先经 M 搬到 B 那一侧，
            // 才能用门后相机的投影矩阵求它在 RT 里的位置
            Matrix4x4 vp = gpuProj * worldToCam * m;

            if (mpb == null) mpb = new MaterialPropertyBlock();
            mpb.SetMatrix("_PortalVP", vp);
            screen.SetPropertyBlock(mpb);
        }
    }

    /// <summary>
    /// Lengyel 斜裁剪：改写投影矩阵第三行，让近平面贴在门平面上。
    /// </summary>
    Matrix4x4 MakeOblique(Matrix4x4 proj, Matrix4x4 worldToCam)
    {
        // 门平面：稍微往相机一侧挪一点，避免与墙面共面产生 z-fighting
        Vector3 planePoint = portalB.position - portalB.forward * clipPlaneOffset;

        Vector3 n = worldToCam.MultiplyVector(portalB.forward);
        Vector3 p = worldToCam.MultiplyPoint3x4(planePoint);

        Vector4 plane = new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, p));

        Vector4 q = proj.inverse * new Vector4(
            Sgn(plane.x),
            Sgn(plane.y),
            1f,
            1f);

        float denom = Vector4.Dot(plane, q);
        if (Mathf.Approximately(denom, 0f)) return proj;

        Vector4 c = plane * (2f / denom);
        Vector4 row3 = proj.GetRow(3);
        proj.SetRow(2, c - row3);

        // 自检：门后 5 米必须保留；否则翻转
        Vector3 probe = portalB.position + portalB.forward * 5f;
        Vector3 probeCam = worldToCam.MultiplyPoint3x4(probe);
        Vector4 clip = proj * new Vector4(probeCam.x, probeCam.y, probeCam.z, 1f);
        if (clip.z + clip.w < 0f)
            proj.SetRow(2, -c - row3);

        return proj;
    }

    static float Sgn(float v)
    {
        return v >= 0f ? 1f : -1f;
    }
}


