using UnityEngine;

/// <summary>
/// 竖直发射型传送门：入口和出口都是「地板门」，法线朝上。
///
/// 与 PortalTeleport 的区别：
///   1) 位置和竖直速度仍按同一套矩阵映射，所以往下掉进去会等速往上弹出来；
///   2) 不改玩家朝向 —— 地板门对地板门时那个 180° 矩阵会把角色上下翻转，
///      这里只搬位置和速度，视线完全不动；
///   3) 同一个脚本能双向挂（A→B 和 B→A 各一个实例），所以掉回出口门会从入口门再弹出去。
/// </summary>
public class PortalVerticalLaunch : MonoBehaviour
{
    [Header("门（A 进，B 出）")]
    public Transform portalA;
    public Transform portalB;
    public Vector2 portalSize = new Vector2(2.4f, 2.4f);

    [Header("角色")]
    public Transform eye;
    public PlayerController player;

    [Header("手感")]
    [Tooltip("出射点沿出口门法线的偏移。0 = 眼睛正好落在出口门面上（能量守恒，来回弹不会越弹越高）")]
    public float exitOffset = 0f;
    public float cooldown = 0.25f;
    [Tooltip("出射速度上限，0 表示不限制。用来避免弹得太高撞到天花板")]
    public float maxLaunchSpeed = 0f;

    private float prevSide = 1f;
    private bool initialised;
    // 两扇门共用一个冷却，防止同一帧来回反复触发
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

        // 门面法向是 local +Z：正 = 在门上方（玩家所在的一侧）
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
        Matrix4x4 m = portalB.localToWorldMatrix
                    * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f))
                    * portalA.worldToLocalMatrix;

        // 关键：以「眼睛」为准做映射，并且只取映射结果里的水平分量，
        // 高度一律按「出口门面 + exitOffset」重算（默认 exitOffset = 0）。
        //
        // 这样进门和出门时眼睛都在门面上、速度大小不变，一次穿越不会凭空多出
        // 高度也不会凭空多出速度，A2 / B2 之间来回弹才会稳定在一个固定高度。
        // （如果沿用矩阵里的高度，地板门对地板门每穿一次就会多 1.6 米，越弹越高。）
        Vector3 eyeWorld = eye.position;
        Vector3 mappedEye = m.MultiplyPoint3x4(eyeWorld);

        Vector3 n = portalB.forward;
        Vector3 tangential = mappedEye - n * Vector3.Dot(mappedEye - portalB.position, n);
        Vector3 newEye = tangential + n * exitOffset;

        // 身体朝向不变，所以直接按"眼睛到脚"的偏移反推脚的位置
        Vector3 newPos = newEye - (eyeWorld - player.transform.position);

        Vector3 velocity = m.rotation * new Vector3(0f, player.VerticalVelocity, 0f);
        if (maxLaunchSpeed > 0f)
            velocity.y = Mathf.Min(velocity.y, maxLaunchSpeed);

        // 朝向一点不动：一个在往下掉的人从一个朝上的门里弹出去，本来就该还是站着的
        player.Teleport(newPos, player.transform.rotation, velocity.y);

        prevSide = 1f;
        lastTeleportTime = Time.time;
        Debug.Log("[PortalVerticalLaunch] " + name + " 出射速度 " + velocity.ToString("F2"));
    }
}
