using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 打包一个带冒烟测试的独立运行版本：
///   场景 = Level01_Tutorial 副本 + AutoSmokeTest 对象
///   输出 = Build/SmokeTest/TutorialSmokeTest.exe
/// 运行：TutorialSmokeTest.exe -batchmode -smoketest -logFile &lt;日志&gt;
/// </summary>
public class BuildSmokeTest
{
    const string LevelScene = "Assets/Scenes/Level01_Tutorial.unity";
    const string TestScene = "Assets/Scenes/_SmokeTest.unity";
    const string OutExe = "Build/SmokeTest/TutorialSmokeTest.exe";

    public static void BuildAndExit()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene(LevelScene);

            var go = new GameObject("AutoSmokeTest");
            go.AddComponent<AutoSmokeTest>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TestScene);
            AssetDatabase.SaveAssets();

            Directory.CreateDirectory(Path.GetDirectoryName(OutExe));

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { TestScene },
                locationPathName = OutExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };

            var report = BuildPipeline.BuildPlayer(opts);
            var result = report.summary.result;
            Debug.Log("[BuildSmokeTest] 打包结果: " + result + "，大小 " + report.summary.totalSize);

            EditorApplication.Exit(result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[BuildSmokeTest] 失败：" + e);
            EditorApplication.Exit(1);
        }
    }
}
