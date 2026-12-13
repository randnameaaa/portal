using UnityEngine;

/// <summary>
/// 新手指引触发区：玩家走进去时显示这句话，走出去就收起。
/// 勾选 isCheckpoint 就同时把这个位置记成重生点。
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class TutorialZone : MonoBehaviour
{
    [TextArea(1, 4)] public string message;
    public bool isCheckpoint = false;

    void Reset()
    {
        var bc = GetComponent<BoxCollider>();
        bc.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (TutorialHUD.Instance != null)
            TutorialHUD.Instance.Add(this);

        if (isCheckpoint)
        {
            var pc = other.GetComponent<PlayerController>();
            if (pc != null)
            {
                // 存档点的 y 取「触发区底面 + 5cm」：
                // 第 3、4 关的存档点都不在 0 米地面上（第 3 关在 22 米高的平台上）
                var bc = GetComponent<BoxCollider>();
                float bottomY = transform.position.y + bc.center.y - bc.size.y * 0.5f;
                Vector3 p = new Vector3(transform.position.x, bottomY + 0.05f, transform.position.z);
                pc.SetRespawnPoint(p);
                // 记进全局存档：按 R 重载场景后从这里开始
                CheckpointState.Save(p, other.transform.eulerAngles.y);
                Debug.Log("[Checkpoint] 存档点已记录：" + p);
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (TutorialHUD.Instance != null)
            TutorialHUD.Instance.Remove(this);
    }
}
