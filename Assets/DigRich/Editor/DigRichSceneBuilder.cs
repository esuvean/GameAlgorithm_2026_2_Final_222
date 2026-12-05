using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DigRich.EditorTools
{
    /// <summary>
    /// 메뉴 한 번으로 씬 만들기·빌드하기 (교수님 강의의 SceneBuilder 방식).
    ///   상단 메뉴 [삽질부자] → 1. 게임 씬 만들기 / 2. 윈도우 빌드
    /// </summary>
    public static class DigRichSceneBuilder
    {
        private const string SceneFolder = "Assets/DigRich/Scenes";
        private const string ScenePath = SceneFolder + "/DigRich.unity";

        [MenuItem("삽질부자/1. 게임 씬 만들기", priority = 1)]
        public static void BuildScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!Directory.Exists(SceneFolder)) Directory.CreateDirectory(SceneFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(140, 196, 236, 255);
            camGo.transform.position = new Vector3(0f, 0f, -13f);
            camGo.AddComponent<AudioListener>();

            new GameObject("DigRichGame").AddComponent<DigRichGame>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "삽질부자";
            PlayerSettings.companyName = "2024137020 이수빈";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            Debug.Log("[삽질부자] 씬을 만들었습니다: " + ScenePath + "  ▶ Play 버튼을 누르면 게임이 시작됩니다.");
        }

        [MenuItem("삽질부자/2. 윈도우 빌드 (Builds 폴더)", priority = 2)]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) BuildScene();

            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/DigRich/DigRich.exe"));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log("[삽질부자] 빌드 성공: " + output);
                EditorUtility.RevealInFinder(output);
            }
            else
            {
                Debug.LogError("[삽질부자] 빌드 실패: " + report.summary.result + "  (Unity Hub에서 Windows Build Support 모듈이 설치됐는지 확인하세요)");
            }
        }
    }
}
