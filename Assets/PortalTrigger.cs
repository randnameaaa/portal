using UnityEngine;

public class PortalTrigger : MonoBehaviour
{
    public Transform portalA;        // 入口门
    public Transform portalB;        // 出口门
    public Transform player;         // 玩家物体
    public float pushOut = 0.5f;     // 传送后从出口往前推的距离
    public float cooldown = 0.5f;    // 所有传送门共享的冷却

    private static float lastTeleportTime = -999f;

    void OnTriggerEnter(Collider other)
    {
        if (player == null || other.gameObject != player.gameObject) return;
        if (Time.time - lastTeleportTime < cooldown) return;

        // 与门后相机完全相同的矩阵
        Matrix4x4 m = portalB.localToWorldMatrix
                    * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f))
                    * portalA.worldToLocalMatrix;

        Vector3 newPos = m.MultiplyPoint3x4(player.position);
        Quaternion newRot = m.rotation * player.rotation;

        // 推出出口，避免刚落地又触发
        newPos += portalB.forward * pushOut;

        // CharacterController 会接管 Transform，必须临时禁用
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.SetPositionAndRotation(newPos, newRot);
        if (cc != null) cc.enabled = true;

        lastTeleportTime = Time.time;
    }
}
