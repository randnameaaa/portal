using UnityEngine;

/// <summary>
/// 第二关的终点：穿过右上角门洞进到终点房时，屏幕上显示通关大字。
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class Level2Exit : MonoBehaviour
{
    public static bool Reached;

    public string message = "第二关完成 —— 你把下落的速度换成了高度。";

    void Reset()
    {
        var bc = GetComponent<BoxCollider>();
        bc.isTrigger = true;
    }

    void Start()
    {
        Reached = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (Reached || !other.CompareTag("Player")) return;

        Reached = true;
        if (TutorialHUD.Instance != null)
            TutorialHUD.Instance.SetPersistent(message);

        Debug.Log("[Level2Exit] 第二关完成");
    }
}
