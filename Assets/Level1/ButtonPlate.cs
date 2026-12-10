using UnityEngine;

/// <summary>
/// 第一关的机关按钮：盘上有东西压着就点亮（箱子或玩家都算），
/// 同时把出口门板收进地板、屏幕上方显示通关提示。
/// 一旦压着的东西弹开/走开，机关立刻复原（灯灭、门板升回、提示收起）。
/// </summary>
public class ButtonPlate : MonoBehaviour
{
    /// <summary>当前是否被压住（一次性判定的地方改成读这个）。</summary>
    public static bool Pressed;

    public Transform plate;               // 可以下压的盘
    public Renderer plateRenderer;
    public Material idleMaterial;
    public Material activeMaterial;

    public Transform gatePanel;           // 出口的门板
    public float gateSlide = -3.0f;       // 解开后沿 Y 移动多少（负 = 收进地板）

    public Light indicator;               // 按钮上的灯
    public string pressedMessage = "机关已激活 —— 第一关完成！";

    public float pressDwell = 0.12f;      // 压住多久才算按下（滤掉弹跳）
    public float releaseDwell = 0.2f;     // 松开多久才算弹开
    public float animateTime = 0.35f;     // 盘/门动画时长

    private Vector3 plateBase;
    private Vector3 gateBase;
    private float press;                  // 0..1 动画值
    private bool pressed;
    private float heldTime;
    private float freeTime;

    void Start()
    {
        if (plate != null) plateBase = plate.position;
        if (gatePanel != null) gateBase = gatePanel.position;
        Pressed = false;
        pressed = false;
        press = 0f;
        SyncVisual(false);
    }

    /// <summary>盘正上方有没有有效重量（玩家或没被拿起的箱子）。</summary>
    private bool WeightPresent()
    {
        Vector3 c = plateBase;

        var player = Object.FindObjectOfType<PlayerController>();
        if (player != null && Above(c, player.transform.position))
            return true;

        foreach (var carry in Object.FindObjectsOfType<Carryable>())
        {
            if (carry.held) continue;
            if (carry.body != null && carry.body.isKinematic) continue;
            if (Above(c, carry.transform.position))
                return true;
        }
        return false;
    }

    // 水平方向落在盘的范围内、竖直方向贴着盘面
    private static bool Above(Vector3 center, Vector3 p)
    {
        return Mathf.Abs(p.x - center.x) < 1.05f
            && Mathf.Abs(p.z - center.z) < 1.05f
            && p.y > -0.3f && p.y < 0.9f;
    }

    void Update()
    {
        bool weight = WeightPresent();

        if (weight)
        {
            freeTime = 0f;
            heldTime += Time.deltaTime;
            if (!pressed && heldTime >= pressDwell) SetPressed(true);
        }
        else
        {
            heldTime = 0f;
            freeTime += Time.deltaTime;
            if (pressed && freeTime >= releaseDwell) SetPressed(false);
        }

        float target = pressed ? 1f : 0f;
        press = Mathf.MoveTowards(press, target, Time.deltaTime / Mathf.Max(0.01f, animateTime));

        if (plate != null)
            plate.position = plateBase - Vector3.up * (0.08f * press);
        if (gatePanel != null)
            gatePanel.position = gateBase + Vector3.up * (gateSlide * press);
    }

    private void SetPressed(bool value)
    {
        pressed = value;
        Pressed = value;
        SyncVisual(value);

        // 玩家自己在按钮房里时，优先显示“你不用进来”的提示
        if (TutorialHUD.Instance != null && !PenaltyZone.PlayerInside)
            TutorialHUD.Instance.SetPersistent(value ? pressedMessage : "");

        Debug.Log(value ? "[ButtonPlate] 机关激活" : "[ButtonPlate] 机关复原");
    }

    private void SyncVisual(bool value)
    {
        if (plateRenderer != null)
        {
            var mat = value ? activeMaterial : idleMaterial;
            if (mat != null) plateRenderer.sharedMaterial = mat;
        }

        if (indicator != null)
        {
            indicator.color = value ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.25f, 0.2f);
            indicator.intensity = value ? 2.2f : 1.3f;
        }
    }
}
