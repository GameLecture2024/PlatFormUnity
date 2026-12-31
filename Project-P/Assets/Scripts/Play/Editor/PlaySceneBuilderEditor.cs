#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using CloudPostOffice.Play;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CloudPostOffice.Play.Editor
{
    public static class PlaySceneBuilderEditor
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = "Assets/Scenes/Play.unity";

        [MenuItem("CloudPostOffice/Build Play Scene")]
        public static void BuildPlayScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.114f, 0.173f, 0.302f, 1f);
            cam.orthographic = true;

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<StandaloneInputModule>();

            GameObject canvasObj = new GameObject("Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            TMP_FontAsset koreanFont = FindKoreanTMPFont();

            RectTransform bgRt = CreateUIObject("Background", canvasObj.transform);
            StretchFull(bgRt);
            bgRt.gameObject.AddComponent<Image>().color = new Color(0.114f, 0.173f, 0.302f, 1f);

            RectTransform sunRt = CreateUIObject("SunCircle", canvasObj.transform);
            sunRt.anchorMin = new Vector2(1f, 1f);
            sunRt.anchorMax = new Vector2(1f, 1f);
            sunRt.pivot = new Vector2(0.5f, 0.5f);
            sunRt.anchoredPosition = new Vector2(-160f, -290f);
            sunRt.sizeDelta = new Vector2(130f, 130f);
            Image sunImg = sunRt.gameObject.AddComponent<Image>();
            sunImg.sprite = RuntimeShapeSpriteFactory.CreateCircle(128);
            sunImg.color = new Color(1f, 0.886f, 0.6f, 1f);

            RectTransform topBar = CreateUIObject("TopBar", canvasObj.transform);
            topBar.anchorMin = new Vector2(0.5f, 1f);
            topBar.anchorMax = new Vector2(0.5f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.anchoredPosition = new Vector2(0f, -40f);
            topBar.sizeDelta = new Vector2(980f, 120f);

            RectTransform scoreRt = CreateUIObject("ScoreText", topBar);
            scoreRt.anchorMin = new Vector2(0f, 0.5f);
            scoreRt.anchorMax = new Vector2(0f, 0.5f);
            scoreRt.pivot = new Vector2(0f, 0.5f);
            scoreRt.anchoredPosition = new Vector2(20f, 0f);
            scoreRt.sizeDelta = new Vector2(520f, 95f);
            TextMeshProUGUI scoreTmp = CreateTMP(scoreRt, "1,240", 68, FontStyles.Bold, Color.white, TextAlignmentOptions.Left, koreanFont);

            RectTransform pauseRt = CreateUIObject("PauseButton", topBar);
            pauseRt.anchorMin = new Vector2(1f, 0.5f);
            pauseRt.anchorMax = new Vector2(1f, 0.5f);
            pauseRt.pivot = new Vector2(1f, 0.5f);
            pauseRt.anchoredPosition = new Vector2(-20f, 0f);
            pauseRt.sizeDelta = new Vector2(105f, 105f);
            Image pauseBg = pauseRt.gameObject.AddComponent<Image>();
            pauseBg.color = new Color(0.294f, 0.514f, 0.898f, 1f);
            Button pauseBtn = pauseRt.gameObject.AddComponent<Button>();

            RectTransform pauseTxtRt = CreateUIObject("PauseIconText", pauseRt);
            StretchFull(pauseTxtRt);
            CreateTMP(pauseTxtRt, "II", 44, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, koreanFont);

            RectTransform timerBgRt = CreateUIObject("TimerBar", canvasObj.transform);
            timerBgRt.anchorMin = new Vector2(0.5f, 1f);
            timerBgRt.anchorMax = new Vector2(0.5f, 1f);
            timerBgRt.pivot = new Vector2(0.5f, 1f);
            timerBgRt.anchoredPosition = new Vector2(0f, -185f);
            timerBgRt.sizeDelta = new Vector2(980f, 36f);
            timerBgRt.gameObject.AddComponent<Image>().color = new Color(0.196f, 0.282f, 0.451f, 1f);

            RectTransform timerFillRt = CreateUIObject("Fill", timerBgRt);
            StretchFull(timerFillRt);
            timerFillRt.offsetMin = new Vector2(6f, 6f);
            timerFillRt.offsetMax = new Vector2(-6f, -6f);
            Image timerFillImg = timerFillRt.gameObject.AddComponent<Image>();
            timerFillImg.sprite = RuntimeShapeSpriteFactory.CreateSquare(32);
            timerFillImg.type = Image.Type.Filled;
            timerFillImg.fillMethod = Image.FillMethod.Horizontal;
            timerFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            timerFillImg.fillAmount = 0.78f;
            timerFillImg.color = new Color(0.969f, 0.776f, 0.267f, 1f);

            RectTransform streakRt = CreateUIObject("StreakText", canvasObj.transform);
            streakRt.anchorMin = new Vector2(0.5f, 1f);
            streakRt.anchorMax = new Vector2(0.5f, 1f);
            streakRt.pivot = new Vector2(0.5f, 1f);
            streakRt.anchoredPosition = new Vector2(0f, -295f);
            streakRt.sizeDelta = new Vector2(600f, 60f);
            TextMeshProUGUI streakTmp = CreateTMP(streakRt, "연속 3통", 40, FontStyles.Bold, new Color(0.969f, 0.776f, 0.267f, 1f), TextAlignmentOptions.Center, koreanFont);

            RectTransform cardRt = CreateUIObject("LetterCard", canvasObj.transform);
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = new Vector2(0f, 115f);
            cardRt.sizeDelta = new Vector2(740f, 760f);
            cardRt.gameObject.AddComponent<Image>().color = new Color(0.969f, 0.945f, 0.898f, 1f);
            StampCardView cardView = cardRt.gameObject.AddComponent<StampCardView>();

            RectTransform promptRt = CreateUIObject("PromptText", cardRt);
            promptRt.anchorMin = new Vector2(0.5f, 1f);
            promptRt.anchorMax = new Vector2(0.5f, 1f);
            promptRt.pivot = new Vector2(0.5f, 1f);
            promptRt.anchoredPosition = new Vector2(0f, -45f);
            promptRt.sizeDelta = new Vector2(640f, 55f);
            TextMeshProUGUI promptTmp = CreateTMP(promptRt, "이 우표는 어느 우체통?", 34, FontStyles.Normal, new Color(0.369f, 0.392f, 0.447f, 1f), TextAlignmentOptions.Center, koreanFont);

            RectTransform stampFrameRt = CreateUIObject("StampFrame", cardRt);
            stampFrameRt.anchorMin = new Vector2(0.5f, 0.5f);
            stampFrameRt.anchorMax = new Vector2(0.5f, 0.5f);
            stampFrameRt.pivot = new Vector2(0.5f, 0.5f);
            stampFrameRt.anchoredPosition = new Vector2(0f, 20f);
            stampFrameRt.sizeDelta = new Vector2(420f, 420f);
            stampFrameRt.gameObject.AddComponent<Image>().color = new Color(0.937f, 0.894f, 0.824f, 1f);

            RectTransform stampShapeRt = CreateUIObject("StampShapeImage", stampFrameRt);
            stampShapeRt.anchorMin = new Vector2(0.5f, 0.5f);
            stampShapeRt.anchorMax = new Vector2(0.5f, 0.5f);
            stampShapeRt.pivot = new Vector2(0.5f, 0.5f);
            stampShapeRt.anchoredPosition = Vector2.zero;
            stampShapeRt.sizeDelta = new Vector2(270f, 270f);
            Image stampShapeImg = stampShapeRt.gameObject.AddComponent<Image>();
            stampShapeImg.sprite = RuntimeShapeSpriteFactory.CreateCircle(256);
            stampShapeImg.color = new Color(0.949f, 0.518f, 0.471f, 1f);

            RectTransform stampNameRt = CreateUIObject("StampNameText", cardRt);
            stampNameRt.anchorMin = new Vector2(0.5f, 0f);
            stampNameRt.anchorMax = new Vector2(0.5f, 0f);
            stampNameRt.pivot = new Vector2(0.5f, 0f);
            stampNameRt.anchoredPosition = new Vector2(0f, 55f);
            stampNameRt.sizeDelta = new Vector2(600f, 80f);
            TextMeshProUGUI stampNameTmp = CreateTMP(stampNameRt, "동그라미", 58, FontStyles.Bold, new Color(0.137f, 0.161f, 0.192f, 1f), TextAlignmentOptions.Center, koreanFont);

            RectTransform gridRt = CreateUIObject("MailboxGrid", canvasObj.transform);
            gridRt.anchorMin = new Vector2(0.5f, 0f);
            gridRt.anchorMax = new Vector2(0.5f, 0f);
            gridRt.pivot = new Vector2(0.5f, 0f);
            gridRt.anchoredPosition = new Vector2(0f, 60f);
            gridRt.sizeDelta = new Vector2(980f, 510f);

            GridLayoutGroup grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(475f, 240f);
            grid.spacing = new Vector2(30f, 30f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            var mailboxConfigs = new (string objName, string label, Color bg, Color slot, Sprite icon)[]
            {
                ("Mailbox_Circle", "동그라미", new Color(0.949f, 0.518f, 0.471f, 1f), new Color(0.851f, 0.408f, 0.361f, 1f), RuntimeShapeSpriteFactory.CreateCircle(128)),
                ("Mailbox_Square", "네모", new Color(0.392f, 0.773f, 0.639f, 1f), new Color(0.286f, 0.651f, 0.522f, 1f), RuntimeShapeSpriteFactory.CreateSquare(128)),
                ("Mailbox_Triangle", "세모", new Color(0.969f, 0.710f, 0.263f, 1f), new Color(0.851f, 0.588f, 0.169f, 1f), RuntimeShapeSpriteFactory.CreateTriangle(128)),
                ("Mailbox_Hexagon", "육각형", new Color(0.616f, 0.522f, 0.910f, 1f), new Color(0.490f, 0.396f, 0.800f, 1f), RuntimeShapeSpriteFactory.CreateHexagon(128))
            };

            List<MailboxButtonView> mailboxViews = new List<MailboxButtonView>();
            foreach (var cfg in mailboxConfigs)
            {
                RectTransform boxRt = CreateUIObject(cfg.objName, gridRt);
                Image boxBg = boxRt.gameObject.AddComponent<Image>();
                boxBg.color = cfg.bg;
                Button boxBtn = boxRt.gameObject.AddComponent<Button>();

                RectTransform slotRt = CreateUIObject("SlotBar", boxRt);
                slotRt.anchorMin = new Vector2(0.5f, 1f);
                slotRt.anchorMax = new Vector2(0.5f, 1f);
                slotRt.pivot = new Vector2(0.5f, 1f);
                slotRt.anchoredPosition = new Vector2(0f, -24f);
                slotRt.sizeDelta = new Vector2(405f, 22f);
                Image slotImg = slotRt.gameObject.AddComponent<Image>();
                slotImg.color = cfg.slot;

                RectTransform iconRt = CreateUIObject("ShapeIcon", boxRt);
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.anchoredPosition = new Vector2(55f, -15f);
                iconRt.sizeDelta = new Vector2(95f, 95f);
                Image iconImg = iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = cfg.icon;
                iconImg.color = Color.white;

                RectTransform labelRt = CreateUIObject("LabelText", boxRt);
                labelRt.anchorMin = new Vector2(0f, 0.5f);
                labelRt.anchorMax = new Vector2(1f, 0.5f);
                labelRt.pivot = new Vector2(0.5f, 0.5f);
                labelRt.offsetMin = new Vector2(170f, -65f);
                labelRt.offsetMax = new Vector2(-30f, 35f);
                TextMeshProUGUI labelTmp = CreateTMP(labelRt, cfg.label, 48, FontStyles.Bold, new Color(0.137f, 0.161f, 0.192f, 1f), TextAlignmentOptions.Left, koreanFont);

                MailboxButtonView mbView = boxRt.gameObject.AddComponent<MailboxButtonView>();
                SerializedObject mbSo = new SerializedObject(mbView);
                mbSo.FindProperty("button").objectReferenceValue = boxBtn;
                mbSo.FindProperty("backgroundImage").objectReferenceValue = boxBg;
                mbSo.FindProperty("slotImage").objectReferenceValue = slotImg;
                mbSo.FindProperty("iconImage").objectReferenceValue = iconImg;
                mbSo.FindProperty("labelText").objectReferenceValue = labelTmp;
                mbSo.ApplyModifiedPropertiesWithoutUndo();

                mailboxViews.Add(mbView);
            }

            RectTransform pauseOverlayRt = CreateUIObject("PauseOverlay", canvasObj.transform);
            StretchFull(pauseOverlayRt);
            pauseOverlayRt.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.18f, 0.85f);

            RectTransform resumeBtnRt = CreateUIObject("ResumeButton", pauseOverlayRt);
            resumeBtnRt.anchorMin = new Vector2(0.5f, 0.5f);
            resumeBtnRt.anchorMax = new Vector2(0.5f, 0.5f);
            resumeBtnRt.anchoredPosition = new Vector2(0f, 70f);
            resumeBtnRt.sizeDelta = new Vector2(560f, 120f);
            resumeBtnRt.gameObject.AddComponent<Image>().color = new Color(0.969f, 0.776f, 0.267f, 1f);
            Button resumeBtn = resumeBtnRt.gameObject.AddComponent<Button>();
            RectTransform resumeTxtRt = CreateUIObject("Text", resumeBtnRt);
            StretchFull(resumeTxtRt);
            CreateTMP(resumeTxtRt, "계속하기", 46, FontStyles.Bold, new Color(0.137f, 0.161f, 0.192f, 1f), TextAlignmentOptions.Center, koreanFont);

            RectTransform quitBtnRt = CreateUIObject("QuitToTitleButton", pauseOverlayRt);
            quitBtnRt.anchorMin = new Vector2(0.5f, 0.5f);
            quitBtnRt.anchorMax = new Vector2(0.5f, 0.5f);
            quitBtnRt.anchoredPosition = new Vector2(0f, -80f);
            quitBtnRt.sizeDelta = new Vector2(560f, 120f);
            quitBtnRt.gameObject.AddComponent<Image>().color = new Color(0.294f, 0.514f, 0.898f, 1f);
            Button quitBtn = quitBtnRt.gameObject.AddComponent<Button>();
            RectTransform quitTxtRt = CreateUIObject("Text", quitBtnRt);
            StretchFull(quitTxtRt);
            CreateTMP(quitTxtRt, "타이틀로", 46, FontStyles.Bold, Color.white, TextAlignmentOptions.Center, koreanFont);

            pauseOverlayRt.gameObject.SetActive(false);

            PlayHUDView hudView = canvasObj.AddComponent<PlayHUDView>();
            SerializedObject hudSo = new SerializedObject(hudView);
            hudSo.FindProperty("scoreText").objectReferenceValue = scoreTmp;
            hudSo.FindProperty("streakText").objectReferenceValue = streakTmp;
            hudSo.FindProperty("timerFillImage").objectReferenceValue = timerFillImg;
            hudSo.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject cardSo = new SerializedObject(cardView);
            cardSo.FindProperty("cardRoot").objectReferenceValue = cardRt;
            cardSo.FindProperty("stampFrame").objectReferenceValue = stampFrameRt;
            cardSo.FindProperty("stampShapeImage").objectReferenceValue = stampShapeImg;
            cardSo.FindProperty("stampNameText").objectReferenceValue = stampNameTmp;
            cardSo.FindProperty("promptText").objectReferenceValue = promptTmp;
            cardSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject ctrlObj = new GameObject("PlaySceneController");
            PlaySceneController controller = ctrlObj.AddComponent<PlaySceneController>();
            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("hudView").objectReferenceValue = hudView;
            ctrlSo.FindProperty("stampCardView").objectReferenceValue = cardView;
            ctrlSo.FindProperty("pauseOverlay").objectReferenceValue = pauseOverlayRt.gameObject;
            ctrlSo.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            ctrlSo.FindProperty("quitToTitleButton").objectReferenceValue = quitBtn;

            SerializedProperty listProp = ctrlSo.FindProperty("mailboxButtons");
            listProp.arraySize = mailboxViews.Count;
            for (int i = 0; i < mailboxViews.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = mailboxViews[i];
            }
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            if (!Directory.Exists(SceneFolder))
            {
                Directory.CreateDirectory(SceneFolder);
            }
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[CloudPostOffice] Play 씬 생성 완료: {ScenePath}");
        }

        private static RectTransform CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<RectTransform>();
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI CreateTMP(RectTransform parent, string text, float size, FontStyles style, Color color, TextAlignmentOptions align, TMP_FontAsset font)
        {
            TextMeshProUGUI tmp = parent.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static TMP_FontAsset FindKoreanTMPFont()
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (font != null && (font.name.Contains("Noto") || font.name.Contains("Nanum") || font.name.Contains("Pretendard") || font.name.Contains("Malgun") || font.name.Contains("KR")))
                {
                    return font;
                }
            }
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return null;
        }
    }
}
#endif
