using UnityEditor;
using UnityEngine;

namespace BalconyDefense.EditorTools
{
    /// <summary>打包 macOS 可执行文件：Balcony Defense / Build macOS Player。</summary>
    public static class BuildPlayer
    {
        [MenuItem("Balcony Defense/Build macOS Player")]
        public static void Build()
        {
            DoBuild("Builds/BalconyDefense.app", BuildOptions.None);
        }

        /// <summary>开发版（含 -bdautotest 冒烟测试机器人），用于自动化验证。</summary>
        [MenuItem("Balcony Defense/Build macOS Dev Player")]
        public static void BuildDev()
        {
            DoBuild("Builds/Dev/BalconyDefenseDev.app", BuildOptions.Development);
        }

        static void DoBuild(string location, BuildOptions opts)
        {
            PlayerSettings.bundleVersion = System.DateTime.Now.ToString("MM-dd HH:mm");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Chapter1.unity" },
                locationPathName = location,
                target = BuildTarget.StandaloneOSX,
                options = opts
            };
            var result = BuildPipeline.BuildPlayer(options);
            if (result.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
                Debug.Log("打包成功: " + options.locationPathName);
            else
                Debug.LogError("打包失败: " + result.summary.result);
        }
    }
}
