using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 打正式可玩版：Build/PortalDemo/PortalDemo.exe
/// 只有主场景，不带冒烟测试。双击就能玩，不需要装 Unity。
/// </summary>
public class BuildPortalDemo
{
    const string LevelScene = "Assets/Scenes/Level01_Tutorial.unity";
    const string OutDir = "Build/PortalDemo";
    const string OutExe = OutDir + "/PortalDemo.exe";

    [MenuItem("Portal/打包正式版")]
    public static void BuildAndExit()
    {
        try
        {
            // 窗口化 1600x900，可拉伸；全屏在小屏幕上容易把提示框挤掉
            PlayerSettings.companyName = "CG26";
            PlayerSettings.productName = "Portal";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.cg26.portal");

            Directory.CreateDirectory(OutDir);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { LevelScene },
                locationPathName = OutExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None          // 非 Development：去掉调试符号，体积小、帧率稳
            };

            var report = BuildPipeline.BuildPlayer(opts);
            var result = report.summary.result;
            Debug.Log("[BuildPortalDemo] 打包结果: " + result +
                      "，大小 " + (report.summary.totalSize / 1024 / 1024) + " MB -> " + OutExe);

            EditorApplication.Exit(result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[BuildPortalDemo] 失败：" + e);
            EditorApplication.Exit(1);
        }
    }
}