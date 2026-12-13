using UnityEngine;

/// <summary>
/// 通用终点：玩家走进触发器，屏幕上方显示一句通关大字。
///
/// 和 Level2Exit 的区别只有一点：这里不带 static 状态，
/// 所以一局里可以有多个终点（第 2 关一个、第 4 关一个），不会互相顶掉。
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class LevelExit : MonoBehaviour
{
    [TextArea(1, 4)] public string message = "通关！";

    void Reset()
    {
        var bc = GetComponent<BoxCollider>();
        bc.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (TutorialHUD.Instance != null)
            TutorialHUD.Instance.SetPersistent(message);

        Debug.Log("[LevelExit] " + name + " 触发：" + message);
    }
}
