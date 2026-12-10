using UnityEngine;

/// <summary>
/// 可搬动物体（第一关的箱子）。挂在带 Rigidbody 的物体上。
/// 记录出生点，丢进按钮区却没砸中按钮时自动回到出生点，避免卡关。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Carryable : MonoBehaviour
{
    public Rigidbody body;
    public float returnDelay = 2.5f;      // 停在按钮区地面多久后送回
    public float returnMinX = 23.3f;      // 超过这个 x 就算进了按钮区
    public float returnMaxX = 31.2f;

    [HideInInspector] public bool held;

    private Vector3 spawnPos;
    private Quaternion spawnRot;
    private float settleTimer;

    void Awake()
    {
        if (body == null) body = GetComponent<Rigidbody>();
        spawnPos = transform.position;
        spawnRot = transform.rotation;
    }

    public void ResetToSpawn()
    {
        held = false;
        if (body != null)
        {
            body.isKinematic = false;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        transform.SetPositionAndRotation(spawnPos, spawnRot);
        settleTimer = 0f;
    }

    void Update()
    {
        if (held || body == null || body.isKinematic) return;
        if (ButtonPlate.Pressed) return;

        Vector3 p = transform.position;
        bool inButtonArea = p.x > returnMinX && p.x < returnMaxX;
        bool settled = body.velocity.magnitude < 0.6f;

        if (inButtonArea && settled)
        {
            settleTimer += Time.deltaTime;
            if (settleTimer > returnDelay) ResetToSpawn();
        }
        else
        {
            settleTimer = 0f;
        }

        // 掉出世界也回收
        if (p.y < -3f) ResetToSpawn();
    }
}
