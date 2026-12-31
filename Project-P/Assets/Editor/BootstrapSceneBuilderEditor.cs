#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using CloudPostOffice.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CloudPostOffice.Editor
{
    public static class BootstrapSceneBuilderEditor
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string BootstrapScenePath = "Assets/Scenes/Bootstrap.unity";

        [MenuItem("CloudPostOffice/0. Build Bootstrap Scene & Setup Build Settings")]
        public static void BuildBootstrapScene()
        {
            EnsureFolders();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera
            GameObject camObj = new GameObject("Main Camera");
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.137f, 0.200f, 0.408f, 1f); // #233368
            cam.orthographic = true;
            camObj.tag = "MainCamera";

            // 2. Persistent Core Object (GameDataManager)
            GameObject dataManagerObj = new GameObject("GameDataManager");
            dataManagerObj.AddComponent<GameDataManager>();

            // 3. Bootstrap Loader Object
            GameObject bootstrapObj = new GameObject("BootstrapLoader");
            bootstrapObj.AddComponent<BootstrapLoader>();

            // 4. Minimal Loading Canvas (1080 x 1920)
            GameObject canvasObj = new GameObject("BootstrapCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(canvasObj.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.137f, 0.200f, 0.408f, 1f);

            GameObject labelObj = new GameObject("LoadingText");
            labelObj.transform.SetParent(canvasObj.transform, false);
            RectTransform labelRt = labelObj.AddComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0.5f, 0.5f);
            labelRt.anchorMax = new Vector2(0.5f, 0.5f);
            labelRt.sizeDelta = new Vector2(800f, 120f);
            TextMeshProUGUI tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "구름 우체국 준비 중...";
            tmp.fontSize = 48f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            // 5. Save Bootstrap Scene
            EditorSceneManager.SaveScene(scene, BootstrapScenePath);

            // 6. Register Bootstrap at Index 0 in Build Settings
            RegisterBuildSettings();

            AssetDatabase.Refresh();
            Debug.Log("[CloudPostOffice] Bootstrap 씬 생성 및 Build Settings(0번) 등록이 완료되었습니다.");
        }

        private static void EnsureFolders()
        {
            if (!Directory.Exists(ScenesFolder)) Directory.CreateDirectory(ScenesFolder);
            if (!Directory.Exists("Assets/Scripts/Core")) Directory.CreateDirectory("Assets/Scripts/Core");
            if (!Directory.Exists("Assets/Scripts/Core/Editor")) Directory.CreateDirectory("Assets/Scripts/Core/Editor");
        }

        private static void RegisterBuildSettings()
        {
            string[] orderedScenes = new string[]
            {
                "Assets/Scenes/Bootstrap.unity",
                "Assets/Scenes/Title.unity",
                "Assets/Scenes/Shop.unity",
                "Assets/Scenes/Play.unity",
                "Assets/Scenes/Ending.unity"
            };

            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();
            foreach (string path in orderedScenes)
            {
                if (File.Exists(path))
                {
                    buildScenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
        }
    }
}
#endif
