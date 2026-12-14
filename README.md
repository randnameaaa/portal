# Portal —— 计算机图形学大作业

一个类 Portal 的第一人称解谜 demo：走廊 → 箱子砸按钮 → 垂直发射竖井 → 四秒半 → 光穿门。核心是**传送门**（渲染纹理 + 屏幕着色器 + 矩阵映射的穿门）。

## 直接玩（不用装 Unity）

双击 `Build/PortalDemo/PortalDemo.exe`。窗口 1600×900，可拉伸。

如果要自己重新打包：Unity 菜单 `Portal → 打包正式版`，或命令行

```
Unity.exe -batchmode -quit -projectPath <项目路径> -executeMethod BuildPortalDemo.BuildAndExit -logFile <日志>
```

## 环境

- Unity **2022.3.51f1c1**（china 分支）
- **内置渲染管线**（没有用 URP/HDRP，别切管线）

## 怎么打开

1. Unity Hub → Add project from disk → 选这个文件夹（就是含 `Assets/`、`ProjectSettings/` 的那一层）
2. 用 2022.3.51f1c1 打开，等首次导入完成
3. 打开 `Assets/Scenes/Level01_Tutorial.unity`，按 Play

`Library/`、`Build/`、`Logs/`、`Screenshots/` 都已在 `.gitignore` 里排除，导入后 Unity 会自己重建。

## 操作

| 按键 | 作用 |
| --- | --- |
| W A S D | 移动（空中也能控制，横向约 3.8 m/s） |
| 空格 | 跳（1.35 m） |
| 鼠标 | 转视角 |
| E | 拿起 / 扔下箱子 |
| R | 重开本关（有存档点，回到关卡开头而不是整局开头） |
| Esc | 解锁鼠标 |

> 只有第 0 关有文字指引，第一关往后不给提示，自己看、自己试。每关通关时屏幕上方会出一行结算大字。

## 五关流程

1. **第 0 关 · 走廊**：熟悉移动和跳跃。走到门厅，跳进地板上的洞，从隔壁房间天花板掉出来。中间有一面玻璃墙，看得见对面但过不去。
2. **第 1 关 · 按钮房**：透明墙把房间分成玩家区和按钮区。拿起橙色箱子，隔着墙丢进地板上的传送门，箱子从按钮区天花板砸下来压住红盘，南墙的门板收进地板，就能进第二关。
3. **第 2 关 · 竖井**：34 米高的房间，出口在右上角。
   - 青色一对门：地板 A1 ↔ 天花板 B1，跳进去会一圈圈往下掉、越掉越快（终端 35 m/s）。
   - 琥珀色一对门：地板 A2 → 地板 B2。掉到底时按方向键把自己挪进 A2，从 B2 垂直弹起约 29 米。
   - 弹起来后在空中往右飘，落到 22 米高的台子上，穿过东墙门洞即通关。
   - 掉回 B2 也没关系，会从 A2 再弹一次。
4. **第 3 关 · 四秒半**：从第 2 关终点房的东墙门洞走进去。开关在西南角，出口门在正东墙，直线 24.7 米。门只开 4.5 秒，而人跑过去要 5.5 秒。
   - 所以别跑：开关旁边 6 米有一扇地板门，钻下去会从「出口门正上方的天花板」掉出来。
   - 全程大约 3.4 秒：1.3 秒走到门 + 0.4 秒掉进去 + 1.2 秒落地 + 0.5 秒进门。
   - 踩过开关要离开盘子才能再踩一次；门关了走回去重踩即可，不惩罚。
   - 门开着的时候人就站在门洞里的话，门不会硬关（会等人走开），免得把人夹住。
5. **第 4 关 · 借光**：从第 3 关终点小间的东墙门洞走进去。一条水平光从西墙射向东墙，半路被过道上的箱子挡着。
   - 把箱子抱走（E），光穿进东墙的门 A，从北墙的门 B 里出来往南走，打在接收器上，出口门板缩进地板。
   - 出口开在 1.75 米高的平台上，人一跳只有 1.35 米，够不着 —— 得把那个箱子搬到平台下面当台阶。
   - 光一旦被打断（箱子又挡回去），门立刻升回去。
   - 光能穿门，玩家也能穿：门 A 就在东墙上离地 0.8～3.2 米的位置。

## 代码结构

```
Assets/
  PlayerController.cs        角色移动 / 跳跃 / CharacterController / Teleport()
  PortalCameraSync.cs        门后相机跟随（渲染到 RT）
  PortalScreen.shader        把世界坐标反投影到门后相机画面的屏幕着色器
  PortalTeleport.cs          第 0/1 关的穿门（玩家）
  Portal/Glass.shader        单面片菲涅尔玻璃（透明墙）
  Level1/                    箱子抓取、压力式按钮、惩罚区（只提示不传送）
  Level2/PortalVerticalLaunch.cs   竖直发射型穿门（能量守恒，不会越弹越高）
  Level2/Level2Exit.cs       第二关终点
  Level3/TimedSwitch.cs      第 3 关的计时开关（踩一下，门开固定秒数）
  Level3/LevelExit.cs        通用终点（不带 static，一局可以有多个终点）
  Level4/BeamSystem.cs       第 4 关的光束：raycast 追踪 + 穿门换向 + 分段画线
  Level4/BeamReceiver.cs     第 4 关的光接收器：亮灯 + 把门板收进地板
  Tutorial/                  指引区、HUD、存档点、自动冒烟测试
  Editor/TutorialLevelBuilder.cs        第 0~2 关的唯一来源（几何 / 灯光 / 传送门 / 指引区）
  Editor/TutorialLevelBuilder.Level3.cs 第 3 关（同一个类的 partial，构建入口不变）
  Editor/TutorialLevelBuilder.Level4.cs 第 4 关（同上）
  Editor/CaptureScreens.cs         批量机位截图
  Editor/BuildSmokeTest.cs         打包冒烟测试
```

## 重要约定

**不要手动改 `Assets/Scenes/Level01_Tutorial.unity` 的 YAML**。场景是程序化生成的，改了下一次重建就被覆盖。要改关卡，改 `Assets/Editor/TutorialLevelBuilder.cs`，然后菜单里跑重建（或命令行 `-executeMethod TutorialLevelBuilder.BuildBatch`）。

## 自测

命令行（需先 `BuildSmokeTest.BuildAndExit` 打包）：

```
Build\SmokeTest\TutorialSmokeTest.exe -smoketest
```

结果写在 `Build\SmokeTest\smoketest_result.txt`，共 26 项：跳跃、两关穿门、箱子、按钮、存档点、第一二关连通、坠落加速、弹射高度、掉回再弹、能量守恒、终点，第三关 5 项，第四关 6 项。

第三关的自动项（`AutoSmokeTest` 的阶段 14~17）：

1. 从第 2 关往东走，能穿过门洞进第三关，存档点落在 22 米平台上；
2. 踩下开关 → 门板下沉 3 米；
3. 4.5 秒后 → 门板自己回到原位；
4. 地上那扇门 → 落点在出口门口（78,-2）；
5. 走进终点小间 → HUD 出现「第三关完成」。

手感仍然建议手工走一遍：踩开关后直接跑，确认赶到时门已经关了；再走捷径门，确认落地时门还开着。

第四关的自动项（`AutoSmokeTest` 的阶段 18~23）：

1. 从第 3 关终点小间往东走，能穿过门洞进第四关，存档点生效；
2. 箱子挡在光路上时，光打不到接收器、门板不动；
3. 把箱子搬开 → 光穿门 → 打到接收器 → 门板下沉 3 米；
4. 站在地面起跳，最高点够不到 1.75 米的平台；
5. 站在箱子上起跳，最高点够得着；
6. 站上平台走进终点小间，HUD 出现「第四关完成」。

