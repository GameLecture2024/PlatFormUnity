using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ThreeSceneGameBuilderEditor
{
    private const string ScenesFolder = "Assets/Scenes";
    private const string TexturesFolder = "Assets/Textures";
    private const string ControlsImagePath = "Assets/Textures/ControlsGuide.png";

    private const string TitleScenePath = "Assets/Scenes/01_TitleScene.unity";
    private const string ControlsScenePath = "Assets/Scenes/02_ControlsScene.unity";
    private const string GameScenePath = "Assets/Scenes/03_GameScene.unity";

    [MenuItem("Tools/JumpGame/1. 3개 씬 자동 생성 (타이틀 -> 조작법 -> 게임)")]
    public static void BuildAllThreeScenes()
    {
        EnsureFolder(ScenesFolder);
        EnsureFolder(TexturesFolder);
        EnsureTag("Ground");

        // 텍스처 임포트 설정을 Sprite(2D and UI)로 자동 변환
        ConfigureControlsSprite();

        // 1. 타이틀 씬 생성
        CreateTitleScene();

        // 2. 조작법 이미지 씬 생성
        CreateControlsScene();

        // 3. 실제 게임 씬 생성 (발판 10개 + 꼭대기 깃발)
        CreateGameScene();

        // Build Settings(Build Profiles)에 순서대로 등록
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(TitleScenePath, true),
            new EditorBuildSettingsScene(ControlsScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true)
        };

        // 첫 번째 타이틀 씬을 열어서 바로 확인 가능하게 설정
        EditorSceneManager.OpenScene(TitleScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "3개 씬 생성 완료",
            "01_TitleScene -> 02_ControlsScene -> 03_GameScene 생성 및 Build Settings 등록이 완료되었습니다.\n\n" +
            "※ 조작법 이미지를 표시하려면 첨부된 이미지 파일을 'Assets/Textures/ControlsGuide.png' 경로에 넣고 메뉴를 한 번 더 실행하거나 UI Image에 연결하세요.",
            "확인"
        );
    }

    private static void ConfigureControlsSprite()
    {
        if (File.Exists(ControlsImagePath))
        {
            AssetDatabase.ImportAsset(ControlsImagePath);
            TextureImporter importer = AssetImporter.GetAtPath(ControlsImagePath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
            }
        }
    }

    private static void CreateTitleScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        SetupCamera(new Color(0.08f, 0.10f, 0.16f));

        Canvas canvas = CreateCanvas("TitleCanvas");
        CreateEventSystem();

        // 배경 패널
        GameObject bg = CreatePanel(canvas.transform, "Background", new Color(0.08f, 0.10f, 0.16f, 1f));
        StretchFull(bg.GetComponent<RectTransform>());

        // 게임 타이틀 텍스트
        GameObject titleObj = CreateText(canvas.transform, "TitleText", "꼭대기 깃발 점프", 76, FontStyle.Bold, Color.white);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.65f);
        titleRect.anchorMax = new Vector2(0.5f, 0.65f);
        titleRect.sizeDelta = new Vector2(1000, 140);

        // 서브 타이틀 안내
        GameObject subObj = CreateText(canvas.transform, "SubTitleText", "발판 10개를 올라 꼭대기 깃발에 닿으면 클리어!", 30, FontStyle.Normal, new Color(0.75f, 0.82f, 0.95f));
        RectTransform subRect = subObj.GetComponent<RectTransform>();
        subRect.anchorMin = new Vector2(0.5f, 0.52f);
        subRect.anchorMax = new Vector2(0.5f, 0.52f);
        subRect.sizeDelta = new Vector2(1000, 70);

        // 씬 전환 컴포넌트
        SceneLoader loader = canvas.gameObject.AddComponent<SceneLoader>();
        SerializedObject so = new SerializedObject(loader);
        so.FindProperty("nextSceneName").stringValue = "02_ControlsScene";
        so.FindProperty("allowKeyAdvance").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 시작 버튼
        Button startBtn = CreateButton(canvas.transform, "StartButton", "게임 시작 (Space)", new Vector2(0f, -120f), new Vector2(360f, 80f));
        UnityEventTools.AddPersistentListener(startBtn.onClick, loader.LoadNextScene);

        EditorSceneManager.SaveScene(scene, TitleScenePath);
    }

    private static void CreateControlsScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        SetupCamera(new Color(0.06f, 0.08f, 0.13f));

        Canvas canvas = CreateCanvas("ControlsCanvas");
        CreateEventSystem();

        // 어두운 배경
        GameObject bg = CreatePanel(canvas.transform, "Background", new Color(0.06f, 0.08f, 0.13f, 1f));
        StretchFull(bg.GetComponent<RectTransform>());

        // 조작법 이미지 표시 오브젝트
        GameObject imgObj = new GameObject("ControlsGuideImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imgObj.transform.SetParent(canvas.transform, false);
        RectTransform imgRect = imgObj.GetComponent<RectTransform>();
        imgRect.anchorMin = new Vector2(0.05f, 0.14f);
        imgRect.anchorMax = new Vector2(0.95f, 0.95f);
        imgRect.offsetMin = Vector2.zero;
        imgRect.offsetMax = Vector2.zero;

        Image guideImage = imgObj.GetComponent<Image>();
        guideImage.preserveAspect = true;

        Sprite controlsSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ControlsImagePath);
        if (controlsSprite != null)
        {
            guideImage.sprite = controlsSprite;
            guideImage.color = Color.white;
        }
        else
        {
            guideImage.color = new Color(0.14f, 0.17f, 0.25f, 1f);
            GameObject guideNotice = CreateText(
                imgObj.transform,
                "MissingImageNotice",
                "Assets/Textures/ControlsGuide.png 위치에 조작법 이미지를 넣으면 여기에 표시됩니다.",
                28,
                FontStyle.Bold,
                new Color(1f, 0.85f, 0.3f)
            );
            StretchFull(guideNotice.GetComponent<RectTransform>());
        }

        // 씬 전환 컴포넌트
        SceneLoader loader = canvas.gameObject.AddComponent<SceneLoader>();
        SerializedObject so = new SerializedObject(loader);
        so.FindProperty("nextSceneName").stringValue = "03_GameScene";
        so.FindProperty("allowKeyAdvance").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 하단 시작 버튼
        Button playBtn = CreateButton(canvas.transform, "PlayGameButton", "확인 완료 · 스테이지 입장 (Space)", new Vector2(0f, -460f), new Vector2(460f, 70f));
        RectTransform btnRect = playBtn.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0.07f);
        btnRect.anchorMax = new Vector2(0.5f, 0.07f);
        btnRect.anchoredPosition = Vector2.zero;
        UnityEventTools.AddPersistentListener(playBtn.onClick, loader.LoadNextScene);

        EditorSceneManager.SaveScene(scene, ControlsScenePath);
    }

    private static void CreateGameScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera cam = SetupCamera(new Color(0.09f, 0.11f, 0.18f));

        Sprite squareSprite = CreateWhiteSquareSprite();

        // 시작 바닥 (StartGround)
        GameObject startGround = CreateSquareObject("StartGround", squareSprite, new Vector3(0f, -3.5f, 0f), new Vector3(12f, 1f, 1f), new Color(0.35f, 0.55f, 0.40f));
        startGround.tag = "Ground";
        startGround.AddComponent<BoxCollider2D>();

        // 발판 10개 생성 (위로 갈수록 크기가 줄어듦)
        GameObject platformsParent = new GameObject("Platforms_10Steps");
        float[] xOffsets = { -2.8f, 2.5f, -2.2f, 2.7f, -2.5f, 2.2f, -2.6f, 2.4f, -1.8f, 1.5f };
        float stepY = 2.0f;
        float startY = -1.5f;
        Vector3 topPlatformPos = Vector3.zero;
        float topPlatformWidth = 1.5f;

        for (int i = 0; i < 10; i++)
        {
            float t = i / 9f;
            float width = Mathf.Lerp(4.2f, 1.3f, t); // 4.2에서 1.3으로 점진적 감소
            float y = startY + i * stepY;
            Vector3 pos = new Vector3(xOffsets[i], y, 0f);

            Color platColor = Color.Lerp(new Color(0.45f, 0.78f, 0.52f), new Color(0.95f, 0.55f, 0.35f), t);
            GameObject plat = CreateSquareObject($"Platform_{(i + 1):00}", squareSprite, pos, new Vector3(width, 0.45f, 1f), platColor);
            plat.transform.SetParent(platformsParent.transform);
            plat.tag = "Ground";
            plat.AddComponent<BoxCollider2D>();

            if (i == 9)
            {
                topPlatformPos = pos;
                topPlatformWidth = width;
            }
        }

        // 꼭대기 깃발 (GoalFlag - Is Trigger)
        Vector3 flagPos = new Vector3(topPlatformPos.x, topPlatformPos.y + 0.85f, 0f);
        GameObject flag = CreateSquareObject("GoalFlag", squareSprite, flagPos, new Vector3(0.5f, 1.2f, 1f), new Color(1f, 0.84f, 0.15f));
        BoxCollider2D flagCol = flag.AddComponent<BoxCollider2D>();
        flagCol.isTrigger = true;
        flag.AddComponent<GoalFlag>();

        // 플레이어 (Player - Gravity Scale 2.5)
        GameObject player = CreateSquareObject("Player", squareSprite, new Vector3(0f, -2.2f, 0f), new Vector3(0.85f, 0.85f, 1f), Color.white);
        player.tag = "Player";

        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 2.5f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        player.AddComponent<BoxCollider2D>();
        player.AddComponent<PlayerController2D>();

        // 메인 카메라를 플레이어 자식으로 배치하여 높이에 따라 추적
        if (cam != null)
        {
            cam.transform.SetParent(player.transform);
            cam.transform.localPosition = new Vector3(0f, 1.8f, -10f);
            cam.orthographicSize = 6.5f;
        }

        EditorSceneManager.SaveScene(scene, GameScenePath);
    }

    private static Camera SetupCamera(Color bgColor)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camObj.tag = "MainCamera";
            cam = camObj.GetComponent<Camera>();
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bgColor;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        return cam;
    }

    private static Canvas CreateCanvas(string name)
    {
        GameObject canvasObj = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static void CreateEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private static GameObject CreateText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color)
    {
        GameObject textObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObj.transform.SetParent(parent, false);
        Text txt = textObj.GetComponent<Text>();
        txt.text = content;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleCenter;
        return textObj;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);

        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Image img = btnObj.GetComponent<Image>();
        img.color = new Color(0.25f, 0.52f, 0.96f, 1f);

        GameObject txtObj = CreateText(btnObj.transform, "Label", label, 28, FontStyle.Bold, Color.white);
        StretchFull(txtObj.GetComponent<RectTransform>());

        return btnObj.GetComponent<Button>();
    }

    private static GameObject CreateSquareObject(string name, Sprite sprite, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.position = pos;
        obj.transform.localScale = scale;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        return obj;
    }

    private static Sprite CreateWhiteSquareSprite()
    {
        Texture2D tex = new Texture2D(16, 16);
        Color[] cols = new Color[16 * 16];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string folderName = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static void EnsureTag(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName) return;
        }
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }
}
