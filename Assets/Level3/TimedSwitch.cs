using UnityEngine;

/// <summary>
/// 计时开关（第 3 关）：踩一下盘，门开固定秒数，然后自己关回去。
///
/// 和 ButtonPlate 的区别：
///   ButtonPlate 是「压着才开、走开就关」，适合"用箱子顶住"的机关；
///   这里是「按一下就开一段时间」，所以要跑 —— 而且这段距离通常跑不到，
///   玩家得自己找一条更短的路（第 3 关那条路是一扇地板门）。
///
/// 用完要等玩家离开盘子才能再踩一次，免得站在上面反复触发。
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class TimedSwitch : MonoBehaviour
{
    public Transform plate;                 // 会往下沉的盘
    public Renderer plateRenderer;
    public Material idleMaterial;
    public Material activeMaterial;

    public Transform gatePanel;             // 被它控制的出口门板
    public float gateSlide = -3f;           // 开门时门板沿 Y 移动多少（负 = 收进地板）

    public Light indicator;                 // 盘子旁边的灯
    public string message = "门开了。";

    public float openSeconds = 4.5f;        // 门保持开启的时间
    public float releaseSeconds = 0.8f;     // 关门后多久才允许再踩
    public float animateTime = 0.25f;       // 盘 / 门动画时长

    private Vector3 plateBase;
    private Vector3 gateBase;
    private Bounds gateVolume;              // 关门后门板占据的空间，用来判断"人还站在门洞里"
    private PlayerController player;        // 缓存，别每帧 FindObjectOfType
    private float press;                    // 0..1 动画值
    private float timer;                    // 剩余开门时间
    private float cool;                     // 冷却
    private bool open;
    private bool armed = true;              // 玩家是否已经离开过盘子（离开才能再触发）

    void Start()
    {
        var bc = GetComponent<BoxCollider>();
        if (bc != null) bc.isTrigger = true;

        plateBase = plate != null ? plate.position : transform.position;
        gateBase = gatePanel != null ? gatePanel.position : Vector3.zero;
        if (gatePanel != null)
        {
            var r = gatePanel.GetComponentInChildren<Renderer>();
            // 门洞体积：门板的世界尺寸各边放宽 0.3 米
            gateVolume = new Bounds(gateBase, (r != null ? r.bounds.size : new Vector3(1f, 3f, 2.4f))
                                             + Vector3.one * 0.6f);
        }
        SyncVisual(false);
    }

    private PlayerController Player
    {
        get
        {
            if (player == null) player = Object.FindObjectOfType<PlayerController>();
            return player;
        }
    }

    /// <summary>玩家是不是站在这块盘上（水平落在盘面范围、竖直贴着盘面）。</summary>
    private bool PlayerOn(Vector3 c)
    {
        var p = Player;
        if (p == null) return false;

        Vector3 pos = p.transform.position;
        return Mathf.Abs(pos.x - c.x) < 1.05f
            && Mathf.Abs(pos.z - c.z) < 1.05f
            && pos.y > c.y - 0.3f && pos.y < c.y + 0.9f;
    }

    /// <summary>玩家（身体中段）是不是在关门后的门洞体积里 —— 是的话先别关，别把人夹住。</summary>
    private bool PlayerInGate()
    {
        var p = Player;
        if (p == null) return false;
        return gateVolume.Contains(p.transform.position + Vector3.up * 0.9f);
    }

    void Update()
    {
        if (timer > 0f)
        {
            timer -= Time.deltaTime;
            // 人还站在门洞里就先别关，等他走开（否则门板会从人身上穿过去）
            if (timer <= 0f)
            {
                if (gatePanel != null && PlayerInGate()) timer = 0.2f;
                else Close();
            }
        }
        if (cool > 0f) cool -= Time.deltaTime;

        bool on = PlayerOn(plateBase);
        if (!on)
        {
            if (!open) armed = true;        // 走开了，下次才能再踩
        }
        else if (armed && !open && cool <= 0f)
        {
            Open();
        }

        float target = open ? 1f : 0f;
        press = Mathf.MoveTowards(press, target, Time.deltaTime / Mathf.Max(0.01f, animateTime));

        if (plate != null)
            plate.position = plateBase - Vector3.up * (0.08f * press);
        if (gatePanel != null)
            gatePanel.position = gateBase + Vector3.up * (gateSlide * press);
    }

    private void Open()
    {
        open = true;
        armed = false;
        timer = openSeconds;
        SyncVisual(true);

        if (TutorialHUD.Instance != null && !string.IsNullOrEmpty(message))
            TutorialHUD.Instance.SetPersistent(message);

        Debug.Log("[TimedSwitch] 开门，保持 " + openSeconds.ToString("F1") + " 秒");
    }

    private void Close()
    {
        open = false;
        timer = 0f;
        cool = releaseSeconds;
        SyncVisual(false);

        var hud = TutorialHUD.Instance;
        // 只清自己那句，别把别人正在显示的提示一起抹掉
        if (hud != null && message == hud.persistentText) hud.SetPersistent("");

        Debug.Log("[TimedSwitch] 关门");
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
            indicator.color = value ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.30f, 0.25f);
            indicator.intensity = value ? 2.2f : 1.3f;
        }
    }
}
