using UnityEngine;

/// <summary>
/// 第一关的搬箱/投掷：走到箱子附近按 E 拿起，再按 E 放下，按鼠标左键沿视线扔出。
/// 挂在 Player 上。
/// </summary>
public class PlayerCarry : MonoBehaviour
{
    public Transform cameraTransform;
    public float pickRange = 3.2f;        // 能拿起的半径
    public float aimDot = 0.45f;          // 视线和箱子的夹角要求（避免背对着捡）
    public float holdDistance = 1.15f;    // 举在相机前多远
    public float throwSpeed = 11f;        // 扔出的初速度

    public Carryable held;

    private readonly Collider[] hits = new Collider[32];

    void Start()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        if (cameraTransform == null) return;

        if (held == null)
        {
            Carryable cand = FindCandidate();
            SetPrompt(cand != null ? "按 E 拿起箱子" : null);
            if (cand != null && Input.GetKeyDown(KeyCode.E)) Pick(cand);
        }
        else
        {
            SetPrompt("按 E 放下 · 鼠标左键扔出去");
            Hold();
            if (Input.GetKeyDown(KeyCode.E))
                Release(false);
            else if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked)
                Release(true);
        }
    }

    private void SetPrompt(string s)
    {
        if (TutorialHUD.Instance != null) TutorialHUD.Instance.SetPrompt(s);
    }

    /// <summary>冒烟测试用：按当前视线找一个可搬物体并拿起（相当于按了一次 E）。</summary>
    public bool GrabForTest()
    {
        if (held != null) return true;
        Carryable c = FindCandidate();
        if (c == null) return false;
        Pick(c);
        return true;
    }

    /// <summary>冒烟测试用：把手里的箱子按指定位置和速度扔出去（走的是和左键完全相同的释放流程）。</summary>
    public bool ThrowForTest(Vector3 worldPos, Vector3 velocity)
    {
        if (held == null) return false;
        Carryable c = held;
        held = null;
        c.held = false;

        c.transform.SetPositionAndRotation(worldPos, cameraTransform.rotation);

        foreach (var col in c.GetComponentsInChildren<Collider>())
            if (!col.isTrigger) col.enabled = true;

        c.body.isKinematic = false;
        c.body.velocity = velocity;
        c.body.angularVelocity = Vector3.zero;

        SetPrompt(null);
        return true;
    }

    private Carryable FindCandidate()
    {
        Vector3 center = transform.position + Vector3.up * 0.9f;
        int n = Physics.OverlapSphereNonAlloc(center, pickRange, hits, ~0, QueryTriggerInteraction.Ignore);

        Carryable best = null;
        float bestScore = -1f;
        for (int i = 0; i < n; i++)
        {
            var c = hits[i].GetComponentInParent<Carryable>();
            if (c == null || c.held) continue;

            Vector3 to = c.transform.position - cameraTransform.position;
            float dist = to.magnitude;
            if (dist > pickRange + 0.6f) continue;

            float dot = Vector3.Dot(cameraTransform.forward, to.normalized);
            if (dot < aimDot) continue;

            float score = dot * 2f - dist * 0.3f;
            if (score > bestScore) { bestScore = score; best = c; }
        }
        return best;
    }

    private void Pick(Carryable c)
    {
        held = c;
        c.held = true;
        if (c.body != null)
        {
            c.body.velocity = Vector3.zero;
            c.body.angularVelocity = Vector3.zero;
            c.body.isKinematic = true;
        }
        // 拿着的时候关掉碰撞，否则会把自己顶在墙边动不了
        foreach (var col in c.GetComponentsInChildren<Collider>())
            if (!col.isTrigger) col.enabled = false;
    }

    private void Hold()
    {
        Vector3 p = cameraTransform.position + cameraTransform.forward * holdDistance
                    - Vector3.up * 0.15f;
        held.transform.SetPositionAndRotation(p, cameraTransform.rotation);
    }

    private void Release(bool doThrow)
    {
        Carryable c = held;
        held = null;
        c.held = false;

        Vector3 dir = cameraTransform.forward;
        Vector3 pos = cameraTransform.position + dir * 1.3f - Vector3.up * 0.05f;

        // 出射点如果在墙里，往回收，避免解除碰撞的瞬间被弹飞
        if (Physics.CheckSphere(pos, 0.3f, ~0, QueryTriggerInteraction.Ignore))
        {
            pos = cameraTransform.position + dir * 0.95f - Vector3.up * 0.05f;
            if (Physics.CheckSphere(pos, 0.3f, ~0, QueryTriggerInteraction.Ignore))
                pos = cameraTransform.position + dir * 0.7f + Vector3.up * 0.2f;
        }

        c.transform.SetPositionAndRotation(pos, cameraTransform.rotation);

        foreach (var col in c.GetComponentsInChildren<Collider>())
            if (!col.isTrigger) col.enabled = true;

        if (c.body != null)
        {
            c.body.isKinematic = false;
            c.body.velocity = doThrow ? dir * throwSpeed : Vector3.zero;
            c.body.angularVelocity = doThrow
                ? new Vector3(Random.Range(-3f, 3f), Random.Range(-3f, 3f), Random.Range(-3f, 3f))
                : Vector3.zero;
        }

        SetPrompt(null);
    }
}
