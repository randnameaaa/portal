using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第四关的光束：从发射点沿一个方向走，撞到墙或箱子就停，
/// 撞到「入口门面」就在对面那扇门的出口继续走 —— 也就是光能穿门。
///
/// 每帧重算一遍（最多 maxSegments 段），用几根 LineRenderer 分别画。
/// 穿过一扇门就换一根线，因为两台之间本来就该断开，连成一条会横穿整个房间。
///
/// 玩家不挡光：CharacterController 直接跳过，所以只有箱子和墙能挡。
/// </summary>
public class BeamSystem : MonoBehaviour
{
    [Header("发射")]
    public Vector3 origin;
    public Vector3 direction = Vector3.right;
    public float maxDistance = 220f;
    public int maxSegments = 6;

    [Header("穿门：只从 A 进、从 B 出")]
    public Transform portalA;
    public Transform portalB;
    public Vector2 portalSize = new Vector2(2.4f, 2.4f);

    [Header("接收器")]
    public BeamReceiver receiver;

    [Header("外观")]
    public Color colorClear = new Color(0.42f, 1f, 0.85f);     // 打到接收器
    public Color colorBlocked = new Color(1f, 0.40f, 0.30f);   // 半路被挡

    public bool ReachedReceiver { get; private set; }
    public int SegmentCount { get; private set; }

    private readonly List<Vector3>[] segPts = new List<Vector3>[8];
    private LineRenderer[] lrs;
    private readonly RaycastHit[] hits = new RaycastHit[32];

    void Awake()
    {
        EnsureInit();
    }

    /// <summary>运行时和编辑器截图两种情况下都要能跑，所以初始化放在这里显式做。</summary>
    private void EnsureInit()
    {
        if (segPts[0] == null)
            for (int i = 0; i < segPts.Length; i++) segPts[i] = new List<Vector3>(8);

        if (lrs == null) BuildRenderers();
    }

    /// <summary>第一根用组件自带的 LineRenderer，其余按需在运行时补出来。</summary>
    private void BuildRenderers()
    {
        var baseLr = GetComponent<LineRenderer>();
        lrs = new LineRenderer[segPts.Length];
        lrs[0] = baseLr;

        var mat = baseLr != null ? baseLr.sharedMaterial : null;
        float width = baseLr != null ? baseLr.widthMultiplier : 0.05f;

        for (int i = 1; i < lrs.Length; i++)
        {
            var go = new GameObject("BeamSeg" + i);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.widthMultiplier = width;
            lrs[i] = lr;
        }

        foreach (var lr in lrs)
        {
            if (lr == null) continue;
            lr.useWorldSpace = true;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.positionCount = 0;
        }
    }

    void Update()
    {
        Refresh();
    }

    /// <summary>立刻重算一遍并更新线段（编辑器截图时手动调它，因为非运行状态 Update 不跑）。</summary>
    public void Refresh()
    {
        EnsureInit();
        if (lrs == null) return;

        Trace();
        ApplyVisuals();

        if (receiver != null) receiver.SetHit(ReachedReceiver);
    }

    private void Trace()
    {
        foreach (var l in segPts) l.Clear();

        Vector3 o = origin;
        Vector3 d = direction.normalized;

        int seg = 0;
        segPts[0].Add(o);
        ReachedReceiver = false;

        for (int step = 0; step < maxSegments; step++)
        {
            float solidDist = maxDistance;      // 最近的实体（墙 / 箱子）
            BeamReceiver rec = null;
            float recDist = float.MaxValue;

            int n = Physics.RaycastNonAlloc(new Ray(o, d), hits, maxDistance, ~0, QueryTriggerInteraction.Collide);
            for (int k = 0; k < n; k++)
            {
                var c = hits[k].collider;
                if (c == null) continue;

                // 人不挡光
                if (c.GetComponentInParent<CharacterController>() != null) continue;

                var r = c.GetComponentInParent<BeamReceiver>();
                if (r != null)
                {
                    if (hits[k].distance < recDist) { recDist = hits[k].distance; rec = r; }
                    continue;
                }

                if (c.isTrigger) continue;

                if (hits[k].distance < solidDist) solidDist = hits[k].distance;
            }

            // 这一段里有没有先撞上入口门面
            float tPortal = PortalHit(o, d, portalA, portalSize);
            if (tPortal >= 0f && tPortal < solidDist && tPortal < recDist)
            {
                segPts[seg].Add(o + d * tPortal);

                Matrix4x4 m = portalB.localToWorldMatrix
                            * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f))
                            * portalA.worldToLocalMatrix;

                Vector3 np = m.MultiplyPoint3x4(o + d * tPortal);
                Vector3 nd = (m.rotation * d).normalized;

                o = np + nd * 0.05f;
                d = nd;

                if (seg + 1 >= segPts.Length) break;
                seg++;
                segPts[seg].Add(o);
                continue;
            }

            // 没穿门：这一段到实体或射程尽头为止
            bool hitReceiver = rec != null && recDist <= solidDist + 0.05f;
            segPts[seg].Add(o + d * (hitReceiver ? recDist : solidDist));
            if (hitReceiver) ReachedReceiver = true;
            break;
        }

        SegmentCount = seg + 1;
    }

    /// <summary>
    /// 这段射线会不会穿过这扇门。返回沿射线的距离，没有交点返回 -1。
    /// 约定和 PortalTeleport 一致：门面法线是 local +Z，从 z>0 走到 z&lt;0 才算进。
    /// </summary>
    private float PortalHit(Vector3 o, Vector3 d, Transform portal, Vector2 size)
    {
        if (portal == null) return -1f;

        Vector3 lo = portal.InverseTransformPoint(o);
        Vector3 ld = portal.InverseTransformDirection(d);

        if (lo.z <= 0f) return -1f;      // 起点得在门的正面这一侧
        if (ld.z >= 0f) return -1f;      // 而且是朝着门里走

        float t = -lo.z / ld.z;
        if (t <= 0f || t > maxDistance) return -1f;

        Vector3 local = lo + ld * t;
        if (Mathf.Abs(local.x) > size.x * 0.5f) return -1f;
        if (Mathf.Abs(local.y) > size.y * 0.5f) return -1f;

        return t;
    }

    private void ApplyVisuals()
    {
        Color col = ReachedReceiver ? colorClear : colorBlocked;

        for (int i = 0; i < lrs.Length; i++)
        {
            var lr = lrs[i];
            if (lr == null) continue;

            var pts = segPts[i];
            if (i < SegmentCount && pts.Count >= 2)
            {
                lr.positionCount = pts.Count;
                for (int k = 0; k < pts.Count; k++) lr.SetPosition(k, pts[k]);
                lr.startColor = col;
                lr.endColor = col;
                lr.enabled = true;
            }
            else
            {
                lr.positionCount = 0;
                lr.enabled = false;
            }
        }
    }
}
