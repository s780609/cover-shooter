using System;
using System.IO;
using CoverShooter.Game;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoverShooter.EditorTools
{
    /// <summary>
    /// 由 GameCI 呼叫：建立只有 GameBootstrap 的場景，再輸出網頁版。
    /// </summary>
    public static class WebBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string DefaultOutputPath = "build/WebGL/WebGL";

        [MenuItem("CoverShooter/輸出網頁版")]
        public static void Build()
        {
            try
            {
                CreateScene();
                ApplySettings();

                string output = GetArgument("-customBuildPath") ?? DefaultOutputPath;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = output,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                });

                BuildSummary summary = report.summary;
                Debug.Log($"[WebBuilder] {summary.result}：{output}，{summary.totalSize / 1024 / 1024} MB，{summary.totalTime.TotalSeconds:F0} 秒");
                if (summary.result != BuildResult.Succeeded)
                    Fail($"建置結果是 {summary.result}，錯誤 {summary.totalErrors} 個");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Fail(e.Message);
            }
        }

        private static void CreateScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject(nameof(GameBootstrap), typeof(GameBootstrap));

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException($"無法儲存場景 {ScenePath}");
        }

        private static void ApplySettings()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            // GitHub Pages 不會送 Content-Encoding，少了這項會載入失敗
            PlayerSettings.WebGL.decompressionFallback = true;
            // Pages 會快取舊檔，檔名帶雜湊才不會抓到上一版
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.template = "PROJECT:CoverShooter";
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.runInBackground = false;
        }

        private static string GetArgument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length && args[index + 1].Length > 0 ? args[index + 1] : null;
        }

        private static void Fail(string reason)
        {
            Debug.LogError($"[WebBuilder] 建置失敗：{reason}");
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
        }
    }
}
