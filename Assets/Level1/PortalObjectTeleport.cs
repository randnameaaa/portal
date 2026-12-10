using UnityEngine;

/// <summary>
/// 刚体穿过传送门（第一关的箱子）。
///
/// 和玩家那套 PortalTeleport 同一个思路：每帧比较物体在入口门局部坐标里的 z 正负，
/// 由正变负（从门正面穿进去）且在门矩形内，就用同一套矩阵把位置、旋转、线速度、角速度整体搬过去。
/// 因为入口是竖着的窄缝、出口是天花板，箱子会带着原来的速度从天花板往下掉。
/// </summary>
public class PortalObjectTeleport : MonoBehaviour
{
    public Rigidbody body;

    [Header("门（A 进，B 出）")]
    public Transform portalA;                 // 入口：墙上的矮缝
    public Transform portalB;                 // 出口：天花板
    public Vector2 portalSize = new Vector2(2.4f, 1.3f);

    [Header("手感")]
    public float exitOffset = 0.15f;          // 从出口面再往外推一点
    public float cooldown = 0.15f;

    private float prevSide;
    private bool initialised;
    private float lastTime = -999f;

    void Awake()
    {
        if (body == null) body = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        if (body == null || portalA == null || portalB == null) return;
        if (body.isKinematic) { initialised = false; return; }

        Vector3 local = portalA.InverseTransformPoint(body.position);

        if (!initialised)
        {
            prevSide = local.z;
            initialised = true;
            return;
        }

        float halfX = portalSize.x * 0.5f - 0.03f;
        float halfY = portalSize.y * 0.5f - 0.03f;
        bool inside = Mathf.Abs(local.x) <= halfX && Mathf.Abs(local.y) <= halfY;

        if (prevSide >= 0f && local.z < 0f && inside && Time.time - lastTime > cooldown)
            Teleport();

        prevSide = portalA.InverseTransformPoint(body.position).z;
    }

    private void Teleport()
    {
        Matrix4x4 m = portalB.localToWorldMatrix
                    * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f))
                    * portalA.worldToLocalMatrix;

        // 用「穿门那一瞬间落在门平面上的点」来算出口位置：
        // 否则一步 0.2m 的位移会把箱子映射到出口面另一侧的墙里，卡在天花板里出不来
        Vector3 local = portalA.InverseTransformPoint(body.position);
        local.z = 0f;
        Vector3 onPlane = portalA.TransformPoint(local);

        Vector3 pos = m.MultiplyPoint3x4(onPlane) + portalB.forward * exitOffset;
        Quaternion rot = m.rotation * body.rotation;

        Vector3 vel = m.rotation * body.velocity;
        Vector3 ang = m.rotation * body.angularVelocity;

        body.position = pos;
        body.rotation = rot;
        body.velocity = vel;
        body.angularVelocity = ang;
        body.WakeUp();

        lastTime = Time.time;
        prevSide = portalA.InverseTransformPoint(pos).z;
    }
}
