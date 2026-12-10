using UnityEngine;

/// <summary>
/// 传送门穿越：判定用「眼睛（相机）跨过入口门面」，位移用整台刚体映射，
/// 竖直速度也跟着一起映射过去，所以从地板洞掉进去后，
/// 会带着下落速度从天花板那扇门继续往下掉。
///
/// 与墙上那对门的旧脚本区别：
/// 1. 不靠 OnTriggerEnter，而是每帧检测相机相对门面的正负变化，高速下落也不会漏判；
/// 2. 速度会被矩阵旋转后带走，而不是清掉；
/// 3. 出口偏移沿出口法向（天花板门就是往下推一点），不会把人卡在门框里。
/// </summary>
public class PortalTeleport : MonoBehaviour
{
    [Header("门（A 进，B 出）")]
    public Transform portalA;                       // 入口：地板上的门
    public Transform portalB;                       // 出口：天花板上的门
    public Vector2 portalSize = new Vector2(2.4f, 2.4f);

    [Header("角色")]
    public Transform eye;                            // 相机 Transform，用来判定跨面
    public PlayerController player;

    [Header("手感")]
    public float exitOffset = 0.4f;                  // 从出口面再往外推一点
    public float cooldown = 0.3f;

    private float prevSide = 1f;
    private bool initialised = false;
    private static float lastTeleportTime = -999f;

    void Update()
    {
        if (portalA == null || portalB == null || eye == null || player == null) return;

        Vector3 local = portalA.InverseTransformPoint(eye.position);

        if (!initialised)
        {
            prevSide = local.z;
            initialised = true;
            return;
        }

        // 门面法向是 local +Z：正 = 在门的这一侧（玩家所在的一侧）
        float halfX = portalSize.x * 0.5f - 0.05f;
        float halfY = portalSize.y * 0.5f - 0.05f;
        bool insideRect = Mathf.Abs(local.x) <= halfX && Mathf.Abs(local.y) <= halfY;

        if (prevSide >= 0f && local.z < 0f && insideRect &&
            Time.time - lastTeleportTime > cooldown)
        {
            DoTeleport();
        }

        prevSide = local.z;
    }

    private void DoTeleport()
    {
        // 与门后相机完全相同的矩阵：把 A 侧的位置搬到 B 侧
        Matrix4x4 m = portalB.localToWorldMatrix
                    * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f))
                    * portalA.worldToLocalMatrix;

        Vector3 newPos = m.MultiplyPoint3x4(player.transform.position)
                       + portalB.forward * exitOffset;
        Quaternion newRot = m.rotation * player.transform.rotation;

        // 只把竖直分量带过去：横向位移是每帧输入直接给的，不需要“惯性”
        Vector3 velocity = m.rotation * new Vector3(0f, player.VerticalVelocity, 0f);

        player.Teleport(newPos, newRot, velocity.y);

        prevSide = 1f;
        lastTeleportTime = Time.time;
    }
}
