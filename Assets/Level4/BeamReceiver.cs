using UnityEngine;

/// <summary>
/// 第四关的光接收器：光束打到它，它就把出口门板收进地板。
/// 光一断，门板立刻升回去 —— 这关的解是让光一直照着。
///
/// 自身带一个 trigger 盒，BeamSystem 每帧告诉它"这帧有没有打到"。
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class BeamReceiver : MonoBehaviour
{
    public Transform gatePanel;             // 被它控制的门板
    public float gateSlide = -3f;           // 开门时门板沿 Y 移动多少（负 = 收进地板）
    public float animateTime = 0.3f;

    public Renderer lens;                   // 接收面的透镜
    public Material idleMaterial;
    public Material activeMaterial;

    public Light indicator;                 // 旁边的灯

    public bool IsHit { get; private set; }

    private Vector3 gateBase;
    private float press;                    // 0..1

    void Start()
    {
        var bc = GetComponent<BoxCollider>();
        if (bc != null) bc.isTrigger = true;

        gateBase = gatePanel != null ? gatePanel.position : Vector3.zero;
        Apply(0f);
    }

    /// <summary>由 BeamSystem 每帧调用。</summary>
    public void SetHit(bool value) { IsHit = value; }

    void Update()
    {
        float target = IsHit ? 1f : 0f;
        press = Mathf.MoveTowards(press, target, Time.deltaTime / Mathf.Max(0.01f, animateTime));
        Apply(press);
    }

    private void Apply(float t)
    {
        if (gatePanel != null)
            gatePanel.position = gateBase + Vector3.up * (gateSlide * t);

        if (lens != null)
        {
            var mat = t > 0.5f ? activeMaterial : idleMaterial;
            if (mat != null) lens.sharedMaterial = mat;
        }

        if (indicator != null)
        {
            indicator.color = t > 0.5f ? new Color(0.35f, 1f, 0.7f) : new Color(1f, 0.42f, 0.30f);
            indicator.intensity = Mathf.Lerp(1.2f, 2.4f, t);
        }
    }
}
