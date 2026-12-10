using UnityEngine;

/// <summary>
/// 第一关的“你跑错边了”区域：玩家自己跳进地板传送门、落到玻璃墙后面的按钮区时，
/// 屏幕上方弹一句提示。不再自动传送回去 —— 只能按 R 回到第一关开头。
/// 只认 Player，箱子掉进来不会触发。
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class PenaltyZone : MonoBehaviour
{
    /// <summary>玩家是否在按钮区里（按钮的提示要给这句话让位）。</summary>
    public static bool PlayerInside;

    public string message = "你其实并不用进来 —— 按 R 回到第一关开头";

    private bool ownsMessage;

    void Reset()
    {
        var bc = GetComponent<BoxCollider>();
        bc.isTrigger = true;
    }

    void Start()
    {
        PlayerInside = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerInside = true;
        if (TutorialHUD.Instance != null)
        {
            TutorialHUD.Instance.SetPersistent(message);
            ownsMessage = true;
        }
        Debug.Log("[PenaltyZone] 玩家进了按钮区");
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerInside = false;
        if (ownsMessage && TutorialHUD.Instance != null)
            TutorialHUD.Instance.SetPersistent("");
        ownsMessage = false;
    }
}
