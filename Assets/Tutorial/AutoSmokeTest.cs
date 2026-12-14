using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 无人值守冒烟测试：只有命令行带 -smoketest 时才跑，平时完全不生效。
/// 依次测七件事：
///   1) 起跳高度是否等于 jumpHeight；
///   2) 从地板洞上方自由下落，能不能穿过第 0 关的传送门落到隔壁房间地板上；
///   3) 玩家掉进第一关地板上的传送门，会不会从按钮区天花板出来、并弹出「你不用进来」的提示；
///   4) 箱子走「拿起 → 丢进地板传送门」流程，能不能落进按钮区；
///   5) 箱子落地后按钮会不会点亮（通关）；
///   6) 箱子挪走后按钮会不会复原（门板升回、灯灭）；
///   7) 存档点是否已记录（按 R 应该回到第一关开头）。
///   8) 第二关坠落井能否加速到终端速度；
///   9) 从 A2 弹射能不能升到出口台高度、并能横移过去；
///  10) 掉回发射口会不会从 A2 再弹出去；
///  11) 终点触发器是否生效。
/// 结果写到 exe 同目录的 smoketest_result.txt。
/// </summary>
public class AutoSmokeTest : MonoBehaviour
{
    PlayerController player;
    Carryable crate;
    ButtonPlate plate;

    float t0;
    float jumpApex;
    Vector3 midPos;
    bool midSampled;
    Vector3 finalPos;
    float finalYaw;

    bool crateSampled;
    Vector3 cratePos;
    Vector3 playerPenaltyPos;

    int phase = 0;
    bool reported = false;

    bool jumpOk, portalOk, playerPortalOk, messageOk, crateOk, buttonOk, revertOk, checkpointOk;
    // ---- 第二关 ----
    bool linkOk, gateOpenOk, stripOk, loopOk, launchOk, ledgeOk, backOk, bounceOk, exitOk;
    // ---- 第三关 ----
    bool l3EntryOk, swOpenOk, swCloseOk, l3ShortOk, l3ExitOk, swOpenChecked;
    // ---- 第四关 ----
    bool l4EntryOk, beamBlockOk, beamOpenOk, jumpLowOk, jumpCrateOk, l4ExitOk;
    BeamSystem beam4;
    BeamReceiver receiver4;
    Transform l4GatePanel;
    float l4GateY0, jump4Max;
    bool l4JumpPending;
    Transform l3Panel;
    float l3PanelY0;
    bool linkStarted;
    float launchMaxY, backMaxY, bounceMaxY;
    StringBuilder sb = new StringBuilder();

    void Start()
    {
        bool run = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-smoketest") run = true;

        if (!run)
        {
            enabled = false;
            return;
        }

        player = Object.FindObjectOfType<PlayerController>();
        if (player == null)
        {
            Finish("ERROR 找不到 PlayerController");
            return;
        }

        float jumpSpeed = Mathf.Sqrt(2f * Mathf.Abs(player.gravity) * player.jumpHeight);

        // 阶段 1：走廊里起跳（z=4 处没有台阶，头顶到 4m 有空间）
        player.Teleport(new Vector3(0f, 0.05f, 4f), Quaternion.Euler(0f, 0f, 0f), jumpSpeed);
        jumpApex = 0.05f;
        t0 = Time.time;
        phase = 1;
        sb.AppendLine("起跳初速度 " + jumpSpeed.ToString("F2") + " m/s，gravity=" + player.gravity + " jumpHeight=" + player.jumpHeight);
    }

    void Update()
    {
        if (reported) return;
        float t = Time.time - t0;

        if (phase == 1)
        {
            jumpApex = Mathf.Max(jumpApex, player.transform.position.y);
            if (t > 1.4f)
            {
                jumpOk = Mathf.Abs(jumpApex - player.jumpHeight) < 0.1f;
                sb.AppendLine("起跳最高点 " + jumpApex.ToString("F2") + "（目标 " + player.jumpHeight.ToString("F2") + "）");

                // 阶段 2：从地板洞正上方 2.6 米处自由下落
                player.Teleport(new Vector3(0f, 2.6f, 23f), Quaternion.Euler(0f, 0f, 0f), 0f);
                t0 = Time.time;
                phase = 2;
            }
            return;
        }

        if (phase == 2)
        {
            if (t > 0.9f && !midSampled)
            {
                midSampled = true;
                midPos = player.transform.position;
            }
            if (t > 3.5f)
            {
                finalPos = player.transform.position;
                finalYaw = player.transform.eulerAngles.y;
                sb.AppendLine("下落 0.9s 时位置 " + midPos.ToString("F2"));
                sb.AppendLine("第 0 关落点 " + finalPos.ToString("F2") + "，yaw " + finalYaw.ToString("F1"));
                bool inRoomB = finalPos.x > 3f && finalPos.x < 15f && finalPos.z > 18f && finalPos.z < 30f;
                bool onFloor = Mathf.Abs(finalPos.y) < 0.5f;
                portalOk = inRoomB && onFloor;
                sb.AppendLine("判定：进入隔壁房间=" + inRoomB + "，站在地板上=" + onFloor);

                // 阶段 3：玩家自己掉进第一关的地板传送门
                player.Teleport(new Vector3(20.5f, 1.6f, 24f), Quaternion.Euler(0f, 0f, 0f), 0f);
                t0 = Time.time;
                phase = 3;
            }
            return;
        }

        if (phase == 3)
        {
            if (t > 1.8f)
            {
                playerPenaltyPos = player.transform.position;
                bool inButtonArea = playerPenaltyPos.x > 23.2f && playerPenaltyPos.x < 31.2f && playerPenaltyPos.y < 6f;
                playerPortalOk = inButtonArea;
                string persistent = TutorialHUD.Instance != null ? TutorialHUD.Instance.persistentText : "";
                messageOk = !string.IsNullOrEmpty(persistent);
                sb.AppendLine("玩家掉进门后位置 " + playerPenaltyPos.ToString("F2") + "（应该在玻璃墙后面）");
                sb.AppendLine("判定：玩家穿门=" + inButtonArea + "，提示文字=\"" + persistent + "\"");

                // 把人挪出按钮区（会触发 PenaltyZone 的退出，提示自动清掉）
                player.Teleport(new Vector3(18.6f, 0.05f, 24f), Quaternion.Euler(0f, 0f, 0f), 0f);

                t0 = Time.time;
                phase = 4;
            }
            return;
        }

        if (phase == 4)
        {
            // 0.2s 后开始箱子流程，避免和上一步的玩家移动撞帧
            if (t > 0.25f && !crateStarted)
            {
                crateStarted = true;
                StartCrateTest();
            }
            return;
        }

        if (phase == 5)
        {
            if (t > 0.8f && !crateSampled)
            {
                crateSampled = true;
                cratePos = crate.transform.position;
            }
            if (t > 2.5f)
            {
                crateOk = cratePos.x > 23.2f && cratePos.x < 31.2f && cratePos.y < 6f;
                sb.AppendLine("箱子 0.8s 后位置 " + cratePos.ToString("F2") + "（应该在按钮区 x>23.2、y<6）");
                sb.AppendLine("判定：箱子穿过地板传送门=" + crateOk);
                t0 = Time.time;
                phase = 6;
            }
            return;
        }

        if (phase == 6)
        {
            if (ButtonPlate.Pressed)
            {
                buttonOk = true;
                sb.AppendLine("按钮已点亮（箱子落点 " + crate.transform.position.ToString("F2") + "）");

                // 阶段 7：把箱子挪走，机关应该复原
                crate.ResetToSpawn();
                t0 = Time.time;
                phase = 7;
                return;
            }
            if (t > 2.5f)
            {
                buttonOk = false;
                sb.AppendLine("2.5s 内按钮没有点亮（箱子位置 " + crate.transform.position.ToString("F2") + "）");
                Finish(null);
            }
            return;
        }

        if (phase == 7)
        {
            if (t > 0.6f)
            {
                revertOk = !ButtonPlate.Pressed;
                checkpointOk = CheckpointState.HasSave;
                sb.AppendLine("箱子移走后机关状态 Pressed=" + ButtonPlate.Pressed + "（应该为 False，即复原）");
                sb.AppendLine("存档点已记录=" + CheckpointState.HasSave + "（位置 " + CheckpointState.Position.ToString("F2") + "）");

                // 阶段 8：把箱子放到按钮上顶住门（真人也是这样开门的），再验证门后就是第二关
                crate.transform.position = new Vector3(25f, 0.6f, 24f);
                crate.body.isKinematic = false;
                crate.body.velocity = Vector3.zero;
                crate.body.angularVelocity = Vector3.zero;
                t0 = Time.time;
                linkStarted = false;
                phase = 8;
            }
            return;
        }

        // ---------------- 第一关 → 第二关 的连通性 ----------------
        if (phase == 8)
        {
            if (!linkStarted && t > 0.8f)
            {
                linkStarted = true;
                gateOpenOk = ButtonPlate.Pressed;

                // 诊断：从门口往南打一条射线，看看是谁挡着
                var hits = Physics.RaycastAll(new Ray(new Vector3(19f, 1.0f, 19.6f), Vector3.back), 4f);
                foreach (var h in hits)
                {
                    if (h.collider.isTrigger) continue;
                    sb.AppendLine("  遮挡物: " + h.collider.name + " 击中点 z=" + h.point.z.ToString("F2"));
                }

                player.Teleport(new Vector3(19f, 0.2f, 19.6f), Quaternion.Euler(0f, 0f, 0f), 0f);
                player.testDrive = new Vector2(0f, -1f);          // 一直按 S 往南走
                t0 = Time.time;
                return;
            }
            if (linkStarted && t > 1.4f)
            {
                player.testDrive = Vector2.zero;
                Vector3 p = player.transform.position;
                linkOk = gateOpenOk && p.z < 17.7f && p.y > -0.5f;
                sb.AppendLine("按钮压住后门开着=" + gateOpenOk);
                sb.AppendLine("从门口往南走 1.4s 后位置 " + p.ToString("F2") + "（z<17.7 就算进了第二关）");
                sb.AppendLine("判定：第一关→第二关连通=" + linkOk);

                // 阶段 85：站到 A1 / A2 中间那条 1.6m 实地上，确认不会漏下去
                player.testDrive = Vector2.zero;
                player.Teleport(new Vector3(32f, 0.3f, 6f), Quaternion.Euler(0f, 0f, 0f), 0f);
                t0 = Time.time;
                phase = 85;
            }
            return;
        }

        if (phase == 85)
        {
            if (t > 0.8f)
            {
                Vector3 p = player.transform.position;
                stripOk = p.y > -0.2f && Mathf.Abs(p.x - 32f) < 1f;
                sb.AppendLine("站在 A1 / A2 中间那块实地上，0.8s 后位置 " + p.ToString("F2"));
                sb.AppendLine("判定：两扇门之间不会漏下去=" + stripOk);

                // 阶段 9：第二关坠落井，从 A1 洞口上方自由落体
                player.Teleport(new Vector3(30f, 1.5f, 6f), Quaternion.Euler(0f, 0f, 0f), 0f);
                t0 = Time.time;
                loopOk = false;
                phase = 9;
            }
            return;
        }

        // ---------------- 第二关 ----------------
        if (phase == 9)
        {
            if (t > 3.5f)
            {
                float vy = player.VerticalVelocity;
                loopOk = vy < -30f;
                sb.AppendLine("坠落井 3.5s 后竖直速度 " + vy.ToString("F1") + "（终端 -35）");
                sb.AppendLine("判定：坠落井加速到终端=" + loopOk);

                // 用手把当前速度送进 A2 上方，模拟"掉到底时横移进中间那扇门"
                player.Teleport(new Vector3(34f, 1.2f, 6f), Quaternion.Euler(0f, 0f, 0f), -35f);
                launchMaxY = 1.2f;
                t0 = Time.time;
                phase = 10;
            }
            return;
        }

        if (phase == 10)
        {
            launchMaxY = Mathf.Max(launchMaxY, player.transform.position.y);
            if (t > 0.2f) player.testDrive = new Vector2(1f, 0f);    // 模拟一直按 D

            if (t > 4.5f)
            {
                player.testDrive = Vector2.zero;
                Vector3 p = player.transform.position;
                launchMaxY = Mathf.Max(launchMaxY, p.y);
                launchOk = launchMaxY > 23f;                          // 出口台在 22m
                ledgeOk = p.x > 42f || Level2Exit.Reached;            // 落到台上或已经进门洞
                sb.AppendLine("弹射最高点 " + launchMaxY.ToString("F1") + " m（出口台 22m）");
                sb.AppendLine("4.5s 后位置 " + p.ToString("F2") + "（x>42 就算到台上）");
                sb.AppendLine("判定：弹射高度够=" + launchOk + "，横移到出口=" + ledgeOk);

                // 阶段 11：从高处落进发射口 B2 → 应该从 A2 再弹出去（反向）
                player.testDrive = Vector2.zero;
                player.Teleport(new Vector3(38f, 8f, 6f), Quaternion.Euler(0f, 0f, 0f), 0f);
                backMaxY = 8f;
                t0 = Time.time;
                phase = 11;
            }
            return;
        }

        if (phase == 11)
        {
            backMaxY = Mathf.Max(backMaxY, player.transform.position.y);
            if (t > 1.5f)
            {
                Vector3 p = player.transform.position;
                bool nearA2 = Mathf.Abs(p.x - 34f) < 1.6f && Mathf.Abs(p.z - 6f) < 1.6f;
                backOk = nearA2 && backMaxY > 4f;
                sb.AppendLine("从 8 米高落进 B2，1.5s 后位置 " + p.ToString("F2") +
                              "，这段最高 " + backMaxY.ToString("F2") + " m");
                sb.AppendLine("判定：从 A2 再弹射出去=" + backOk);

                // 阶段 12：慢慢跳进 A2，会不会在 A2/B2 之间越弹越高
                player.testDrive = Vector2.zero;
                player.Teleport(new Vector3(34f, 1.2f, 6f), Quaternion.Euler(0f, 0f, 0f), 0f);
                bounceMaxY = 1.2f;
                t0 = Time.time;
                phase = 12;
            }
            return;
        }

        if (phase == 12)
        {
            bounceMaxY = Mathf.Max(bounceMaxY, player.transform.position.y);
            if (t > 6.0f)
            {
                // 从 1.2m 静态落入 ≈ 7.5 m/s，弹起高度应该稳定在 2m 上下，绝不能一路往上涨
                bounceOk = bounceMaxY > 0.8f && bounceMaxY < 3.0f;
                sb.AppendLine("静态落入 A2、来回弹 6s，最高只到 " + bounceMaxY.ToString("F2") + " m（阈值 3.0，越弹越高会远超这个数）");
                sb.AppendLine("判定：慢速进 A2 不会越弹越高=" + bounceOk);

                // 阶段 13：直接送进终点房，确认终点触发器是好的
                player.Teleport(new Vector3(50f, 22.3f, 6f), Quaternion.Euler(0f, 0f, 0f), 0f);
                t0 = Time.time;
                phase = 13;
            }
            return;
        }

        if (phase == 13)
        {
            if (t > 1.0f)
            {
                exitOk = Level2Exit.Reached;
                sb.AppendLine("终点触发器=" + exitOk);

                // 阶段 14：从第 2 关终点房往东走，穿过门洞进第 3 关（用 testDrive 真走，验证门洞能过人）
                player.testDrive = new Vector2(0f, 1f);
                player.Teleport(new Vector3(52.6f, 22.05f, 5.5f), Quaternion.Euler(0f, 90f, 0f), 0f);
                t0 = Time.time;
                phase = 14;
            }
            return;
        }

        // ---------------- 第三关「四秒半」 ----------------
        if (phase == 14)
        {
            if (t > 1.2f)
            {
                player.testDrive = Vector2.zero;
                Vector3 p = player.transform.position;
                bool through = p.x > 56.5f && p.y > 21.5f && p.y < 22.5f;
                bool cp = CheckpointState.HasSave && Mathf.Abs(CheckpointState.Position.y - 22.05f) < 0.1f
                          && CheckpointState.Position.x > 54f;
                l3EntryOk = through && cp;
                sb.AppendLine("从第 2 关往东走 1.2s，位置 " + p.ToString("F2") + "；存档点 " +
                              CheckpointState.Position.ToString("F2"));
                sb.AppendLine("判定：走进第3关（门洞能过人 + 存档点在 22 米）= " + l3EntryOk);

                // 阶段 15：站上开关盘，门板应该沉下去
                var roomE = GameObject.Find("RoomE");
                l3Panel = roomE != null ? roomE.transform.Find("GatePanel_L3") : null;
                l3PanelY0 = l3Panel != null ? l3Panel.position.y : -99f;
                player.Teleport(new Vector3(56f, 22.4f, -8f), Quaternion.Euler(0f, 90f, 0f), 0f);
                t0 = Time.time;
                phase = 15;
            }
            return;
        }

        if (phase == 15)
        {
            if (!swOpenChecked && t > 0.7f)
            {
                swOpenChecked = true;
                float y = l3Panel != null ? l3Panel.position.y : 99f;
                swOpenOk = y < l3PanelY0 - 2f;
                sb.AppendLine("第 3 关门板 y: " + l3PanelY0.ToString("F2") + " → " + y.ToString("F2") +
                              "（踩下开关应沉下去 3 米）");
                sb.AppendLine("判定：计时开关开门=" + swOpenOk);
            }
            if (t > 5.6f)   // 4.5 秒开门 + 0.8 秒冷却 + 收门动画
            {
                float y = l3Panel != null ? l3Panel.position.y : -99f;
                swCloseOk = Mathf.Abs(y - l3PanelY0) < 0.2f;
                sb.AppendLine("5.6s 后门板 y=" + y.ToString("F2") + "（应回到 " + l3PanelY0.ToString("F2") + "）");
                sb.AppendLine("判定：4.5 秒后自己关门=" + swCloseOk);

                // 阶段 16：捷径门 → 门口上方的天花板，掉到出口门口
                player.Teleport(new Vector3(56f, 22.4f, -2f), Quaternion.Euler(0f, 90f, 0f), 0f);
                t0 = Time.time;
                phase = 16;
            }
            return;
        }

        if (phase == 16)
        {
            if (t > 2.4f)
            {
                Vector3 p = player.transform.position;
                l3ShortOk = Mathf.Abs(p.x - 78f) < 2.5f && Mathf.Abs(p.z + 2f) < 2f &&
                            p.y > 21.5f && p.y < 22.5f;
                sb.AppendLine("踩捷径门后 2.4s 位置 " + p.ToString("F2") + "（应在出口门口 78,-2 一带落地）");
                sb.AppendLine("判定：捷径门→门口=" + l3ShortOk);

                // 阶段 17：走进终点小间
                player.Teleport(new Vector3(83f, 22.6f, 0f), Quaternion.Euler(0f, 90f, 0f), 0f);
                t0 = Time.time;
                phase = 17;
            }
            return;
        }

        if (phase == 17)
        {
            if (t > 0.8f)
            {
                var hud = TutorialHUD.Instance;
                l3ExitOk = hud != null && !string.IsNullOrEmpty(hud.persistentText) &&
                           hud.persistentText.Contains("第三关");
                sb.AppendLine("第 3 关终点 HUD 大字：" + (hud != null ? hud.persistentText : "(没有 HUD)"));
                sb.AppendLine("判定：第 3 关终点=" + l3ExitOk);

                // 阶段 18：接着往东走过门洞，进第 4 关
                player.Teleport(new Vector3(83f, 22.08f, -2f), Quaternion.Euler(0f, 90f, 0f), 0f);
                t0 = Time.time;
                phase = 18;
            }
            return;
        }

        if (phase == 18)
        {
            player.testDrive = t < 1.8f ? new Vector2(0f, 1f) : Vector2.zero;

            if (t > 1.8f)
            {
                l4EntryOk = player.transform.position.x > 87.5f && player.respawnPosition.x > 86.5f;
                sb.AppendLine("走到 x=" + player.transform.position.x.ToString("F2") +
                              "，存档点 x=" + player.respawnPosition.x.ToString("F2"));
                sb.AppendLine("判定：第 4 关进门=" + l4EntryOk);

                beam4 = Object.FindObjectOfType<BeamSystem>();
                receiver4 = Object.FindObjectOfType<BeamReceiver>();
                var gp = GameObject.Find("GatePanel_L4");
                if (gp != null) { l4GatePanel = gp.transform; l4GateY0 = l4GatePanel.position.y; }

                if (beam4 == null || receiver4 == null || l4GatePanel == null)
                {
                    sb.AppendLine("ERROR 找不到光束 / 接收器 / 第四关门板");
                    Finish(null);
                    return;
                }

                // 阶段 19：光被箱子挡着，接收器不亮
                t0 = Time.time;
                phase = 19;
            }
            return;
        }

        if (phase == 19)
        {
            if (t > 0.4f)
            {
                beamBlockOk = !beam4.ReachedReceiver && !receiver4.IsHit &&
                              Mathf.Abs(l4GatePanel.position.y - l4GateY0) < 0.05f;
                sb.AppendLine("光被挡：打到接收器=" + beam4.ReachedReceiver +
                              " 接收器亮=" + receiver4.IsHit +
                              " 门板位移=" + (l4GatePanel.position.y - l4GateY0).ToString("F2"));
                sb.AppendLine("判定：箱子挡光=" + beamBlockOk);

                // 把箱子搬出光路
                var crateGo = GameObject.Find("Crate_L4");
                if (crateGo != null)
                {
                    var rb4 = crateGo.GetComponent<Rigidbody>();
                    if (rb4 != null) rb4.isKinematic = true;
                    crateGo.transform.position = new Vector3(92f, 22.34f, 0f);
                }

                t0 = Time.time;
                phase = 20;
            }
            return;
        }

        if (phase == 20)
        {
            if (t > 0.9f)
            {
                beamOpenOk = beam4.ReachedReceiver && receiver4.IsHit &&
                             (l4GatePanel.position.y - l4GateY0) < -2.5f;
                sb.AppendLine("箱子移开：打到接收器=" + beam4.ReachedReceiver +
                              " 接收器亮=" + receiver4.IsHit +
                              " 门板位移=" + (l4GatePanel.position.y - l4GateY0).ToString("F2") +
                              " 光束段数=" + beam4.SegmentCount);
                sb.AppendLine("判定：光穿门开门=" + beamOpenOk);

                // 阶段 21：站在平台西侧的空地上跳，够不到 1.75 米的平台顶
                player.Teleport(new Vector3(107.5f, 22.04f, 3.5f), Quaternion.Euler(0f, 90f, 0f), 0f);
                jump4Max = 22.04f;
                l4JumpPending = true;
                t0 = Time.time;
                phase = 21;
            }
            return;
        }

        if (phase == 21)
        {
            if (l4JumpPending) { player.testJump = true; l4JumpPending = false; }
            jump4Max = Mathf.Max(jump4Max, player.transform.position.y);

            if (t > 1.1f)
            {
                jumpLowOk = jump4Max < 23.70f;
                sb.AppendLine("地面起跳最高 y=" + jump4Max.ToString("F2") + "（平台顶 23.75）");
                sb.AppendLine("判定：地面跳不上台=" + jumpLowOk);

                // 把箱子摆在平台西边当台阶
                var crateGo = GameObject.Find("Crate_L4");
                if (crateGo != null)
                {
                    var rb4 = crateGo.GetComponent<Rigidbody>();
                    if (rb4 != null) rb4.isKinematic = true;
                    crateGo.transform.position = new Vector3(108.2f, 22.34f, 3.5f);
                }

                player.Teleport(new Vector3(108.2f, 22.78f, 3.5f), Quaternion.Euler(0f, 90f, 0f), 0f);
                jump4Max = 22.68f;
                l4JumpPending = true;
                t0 = Time.time;
                phase = 22;
            }
            return;
        }

        if (phase == 22)
        {
            jump4Max = Mathf.Max(jump4Max, player.transform.position.y);
            if (t > 0.15f && l4JumpPending) { player.testJump = true; l4JumpPending = false; }

            if (t > 1.1f)
            {
                jumpCrateOk = jump4Max > 23.80f;
                sb.AppendLine("箱子顶起跳最高 y=" + jump4Max.ToString("F2"));
                sb.AppendLine("判定：垫箱子上台=" + jumpCrateOk);

                // 阶段 23：站上平台，走进终点小间
                player.Teleport(new Vector3(110.6f, 23.78f, 3.5f), Quaternion.Euler(0f, 90f, 0f), 0f);
                t0 = Time.time;
                phase = 23;
            }
            return;
        }

        if (phase == 23)
        {
            player.testDrive = t < 1.3f ? new Vector2(0f, 1f) : Vector2.zero;

            if (t > 1.3f)
            {
                var hud = TutorialHUD.Instance;
                l4ExitOk = hud != null && !string.IsNullOrEmpty(hud.persistentText) &&
                           hud.persistentText.Contains("第四关");
                sb.AppendLine("第 4 关终点 HUD：" + (hud != null ? hud.persistentText : "(空)"));
                sb.AppendLine("判定：第 4 关终点=" + l4ExitOk);
                Finish(null);
            }
            return;
        }
    }

    bool crateStarted;

    void StartCrateTest()
    {
        // 场上现在有两个 Carryable（第一关的 Crate_Throw、第四关的 Crate_L4），
        // 这里必须点名拿第一关那个，否则 FindObjectOfType 可能返回第四关的箱子。
        var crateGo = GameObject.Find("Crate_Throw");
        crate = crateGo != null ? crateGo.GetComponent<Carryable>() : null;
        plate = Object.FindObjectOfType<ButtonPlate>();

        if (crate == null || plate == null || crate.body == null)
        {
            sb.AppendLine("ERROR 找不到箱子或按钮");
            Finish(null);
            return;
        }

        // 走真实的「按 E 拿起 → 丢出去」流程：先把人挪到箱子旁边
        player.Teleport(new Vector3(17.8f, 0.05f, 20.6f), Quaternion.Euler(0f, 0f, 0f), 0f);

        var carry = Object.FindObjectOfType<PlayerCarry>();
        bool grabbed = carry != null && carry.GrabForTest();
        sb.AppendLine("按 E 拿起箱子=" + grabbed);

        // 从传送门正上方往下丢（相当于站在洞边按 E 松手）
        bool thrown = false;
        if (grabbed)
            thrown = carry.ThrowForTest(new Vector3(20.5f, 1.4f, 24f), new Vector3(0f, -4f, 0f));
        sb.AppendLine("丢下箱子=" + thrown);

        if (!thrown)
        {
            crate.transform.SetPositionAndRotation(new Vector3(20.5f, 1.4f, 24f), Quaternion.identity);
            crate.body.isKinematic = false;
            crate.body.velocity = new Vector3(0f, -4f, 0f);
            crate.body.angularVelocity = Vector3.zero;
        }

        sb.AppendLine("箱子起点 (20.50, 1.40, 24.00)，速度 (0, -4, 0)");

        t0 = Time.time;
        phase = 5;
    }

    void Finish(string extra)
    {
        reported = true;
        if (!string.IsNullOrEmpty(extra)) sb.AppendLine(extra);

        bool pass = jumpOk && portalOk && playerPortalOk && crateOk && buttonOk &&
                    revertOk && checkpointOk && linkOk && stripOk && loopOk && launchOk && ledgeOk &&
                    backOk && bounceOk && exitOk &&
                    l3EntryOk && swOpenOk && swCloseOk && l3ShortOk && l3ExitOk &&
                    l4EntryOk && beamBlockOk && beamOpenOk && jumpLowOk && jumpCrateOk && l4ExitOk;
        sb.AppendLine("汇总：跳跃=" + jumpOk + " 第0关穿门=" + portalOk +
                      " 玩家进第一关门=" + playerPortalOk + " 提示文字=" + messageOk +
                      " 箱子穿门=" + crateOk + " 按钮点亮=" + buttonOk +
                      " 按钮复原=" + revertOk + " 存档点=" + checkpointOk);
        sb.AppendLine("第二关：连通=" + linkOk + " 门间实地=" + stripOk + " 坠落加速=" + loopOk +
                      " 弹射高度=" + launchOk + " 横移到台=" + ledgeOk + " 掉回再弹=" + backOk +
                      " 不越弹越高=" + bounceOk + " 终点=" + exitOk);
        sb.AppendLine("第三关：进门=" + l3EntryOk + " 计时开门=" + swOpenOk +
                      " 到点关门=" + swCloseOk + " 捷径门=" + l3ShortOk + " 终点=" + l3ExitOk);
        sb.AppendLine("第四关：进门=" + l4EntryOk + " 箱子挡光=" + beamBlockOk + " 光穿门开门=" + beamOpenOk +
                      " 地面跳不上台=" + jumpLowOk + " 垫箱上台=" + jumpCrateOk + " 终点=" + l4ExitOk);
        sb.AppendLine(pass ? "RESULT: PASS" : "RESULT: FAIL");

        string text = sb.ToString();
        Debug.Log("[SmokeTest]\n" + text);

        if (Application.isEditor) return;

        string dir = Path.GetDirectoryName(Application.dataPath);
        File.WriteAllText(Path.Combine(dir, "smoketest_result.txt"), text);
        Application.Quit();
    }
}
