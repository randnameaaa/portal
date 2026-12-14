using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("移动")]
    public float moveSpeed = 4.5f;        // 地面移动速度 m/s
    public float airControl = 0.85f;      // 空中横向控制比例
    public float mouseSensitivity = 2f;   // 鼠标灵敏度

    [Header("跳跃 / 重力")]
    public float gravity = -20f;          // 重力加速度
    public float jumpHeight = 1.35f;      // 起跳高度（米）
    public float maxFallSpeed = -35f;     // 下落终端速度，防止穿透
    public float coyoteTime = 0.12f;      // 刚离开地面仍可起跳的宽容时间
    public float jumpBufferTime = 0.12f;  // 落地前按空格也算数

    [Header("引用")]
    public Transform cameraPivot;         // 子物体：相机
    public Vector3 respawnPosition;       // 掉出世界后回到的位置

    [HideInInspector] public Vector2 testDrive;   // 自动测试用：模拟按方向键（x=A/D，y=S/W）
    [HideInInspector] public bool testJump;       // 自动测试用：模拟按一次空格

    private CharacterController cc;
    private float pitch = 0f;             // 抬头/低头角度
    private float yVelocity = 0f;         // 竖直速度
    private float coyoteTimer = 0f;
    private float jumpBufferTimer = 0f;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        respawnPosition = transform.position;
    }

    void Start()
    {
        // 有存档点就直接从存档点开始（按 R 重载场景后生效）
        if (CheckpointState.HasSave)
        {
            respawnPosition = CheckpointState.Position;
            Teleport(CheckpointState.Position, Quaternion.Euler(0f, CheckpointState.Yaw, 0f), 0f);
        }

        Cursor.lockState = CursorLockMode.Locked;  // 锁定鼠标到窗口
        Cursor.visible = false;
    }

    /// <summary>当前竖直速度，传送门用它把速度带过去。</summary>
    public float VerticalVelocity { get { return yVelocity; } }

    /// <summary>
    /// 传送门 / 复活用：瞬移并保留（映射后的）竖直速度。
    /// CharacterController 会接管 Transform，瞬移前必须临时禁用。
    /// </summary>
    public void Teleport(Vector3 pos, Quaternion rot, float verticalSpeed)
    {
        if (cc != null) cc.enabled = false;
        transform.SetPositionAndRotation(pos, rot);
        if (cc != null) cc.enabled = true;

        yVelocity = verticalSpeed;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
    }

    public void SetRespawnPoint(Vector3 p)
    {
        respawnPosition = p;
    }

    void Update()
    {
        // ---- 0. Esc 解锁鼠标，点击锁回去（方便暂停） ----
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // ---- 1. 鼠标环视 ----
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(0f, mouseX, 0f);          // 身体左右转（yaw）
        pitch = Mathf.Clamp(pitch - mouseY, -85f, 85f);
        if (cameraPivot != null)
            cameraPivot.localEulerAngles = new Vector3(pitch, 0f, 0f);

        // ---- 2. 键盘移动 ----
        float h = Input.GetAxis("Horizontal") + testDrive.x;     // A / D
        float v = Input.GetAxis("Vertical")   + testDrive.y;     // W / S
        Vector3 dir = transform.right * h + transform.forward * v;
        if (dir.sqrMagnitude > 1f) dir.Normalize();  // 斜着走不会更快

        // ---- 3. 落地判定 + coyote time ----
        bool grounded = cc.isGrounded;
        if (grounded)
        {
            coyoteTimer = coyoteTime;
            if (yVelocity < 0f) yVelocity = -2f;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        // ---- 4. 跳跃（带输入缓冲，落地前一瞬按下也算） ----
        if (Input.GetKeyDown(KeyCode.Space) || testJump)
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;

        testJump = false;

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            // v = sqrt(2 * g * h)：给定高度反推初速度
            yVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }

        // ---- 5. 重力（用解析位移 v*t + 0.5*g*t^2，帧率再低跳跃高度也准） ----
        float dt = Time.deltaTime;
        float dy = yVelocity * dt + 0.5f * gravity * dt * dt;
        yVelocity += gravity * dt;
        if (yVelocity < maxFallSpeed) yVelocity = maxFallSpeed;

        // ---- 6. 应用位移（空中横向控制打折，让跳跃有惯性） ----
        float control = grounded ? 1f : airControl;
        Vector3 motion = dir * (moveSpeed * control);
        motion.y = dt > 0f ? dy / dt : 0f;
        cc.Move(motion * dt);

        // ---- 7. 掉出世界 → 回到重生点 ----
        if (transform.position.y < -4f)
        {
            Teleport(respawnPosition, Quaternion.Euler(0f, 0f, 0f), 0f);
        }
    }
}
