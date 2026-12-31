#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CloudPostOffice.Title;

namespace CloudPostOffice.EditorTools
{
    public static class TitleSceneBuilderEditor
    {
        private const string SceneFolderPath = "Assets/Scenes";
        private const string TitleScenePath = "Assets/Scenes/Title.unity";

        [MenuItem("CloudPostOffice/1. Build Title Scene")]
        public static void BuildTitleScene()
        {
            EnsureProjectFolders();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#233368");
            cam.orthographic = true;
            camObj.AddComponent<AudioListener>();

            GameObject eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<EventSystem>();
            eventObj.AddComponent<StandaloneInputModule>();

            GameObject canvasObj = new GameObject("Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            Sprite roundedBoxSprite = CreateRoundedRectSprite(128, 128, 28);
            Sprite pillSprite = CreateRoundedRectSprite(256, 128, 64);
            Sprite circleSprite = CreateCircleSprite(128);
            Sprite flapTriangleSprite = CreateDownTriangleSprite(256, 128);
            Sprite sliderIconSprite = CreateSettingsIconSprite(96, 96);

            Font uiFont = GetKoreanFont();

            RectTransform bg = CreatePanel(canvasObj.transform, "Background", Vector2.zero, Vector2.zero, Hex("#233368"), true);
            CreateImage(bg, "Cloud_1", new Vector2(-280f, 620f), new Vector2(520f, 140f), pillSprite, Hex("#2D417E"));
            CreateImage(bg, "Cloud_2", new Vector2(320f, 340f), new Vector2(480f, 130f), pillSprite, Hex("#2D417E"));
            CreateImage(bg, "Cloud_3", new Vector2(-260f, -100f), new Vector2(550f, 140f), pillSprite, Hex("#2D417E"));
            CreateImage(bg, "Cloud_4", new Vector2(180f, -760f), new Vector2(680f, 130f), pillSprite, Hex("#2D417E"));
            CreateImage(bg, "Moon", new Vector2(380f, 620f), new Vector2(160f, 160f), circleSprite, Hex("#FCE79C"));

            RectTransform topBar = CreateEmptyRect(canvasObj.transform, "TopBar", new Vector2(0f, 840f), new Vector2(960f, 120f));
            Button btnSettings = CreateIconButton(topBar, "Btn_Settings", new Vector2(410f, 0f), new Vector2(120f, 120f), roundedBoxSprite, Hex("#568CE8"), sliderIconSprite);

            RectTransform envGroup = CreateEmptyRect(canvasObj.transform, "EnvelopeGroup", new Vector2(0f, 410f), new Vector2(440f, 300f));
            CreateImage(envGroup, "Envelope_Body", Vector2.zero, new Vector2(440f, 300f), roundedBoxSprite, Hex("#FBF6EA"));
            CreateImage(envGroup, "Envelope_Flap", new Vector2(0f, 65f), new Vector2(440f, 170f), flapTriangleSprite, Hex("#EFE4CE"));
            CreateImage(envGroup, "Envelope_Stamp", new Vector2(155f, 85f), new Vector2(76f, 76f), circleSprite, Hex("#F47B6B"));

            RectTransform textGroup = CreateEmptyRect(canvasObj.transform, "TextGroup", new Vector2(0f, 40f), new Vector2(960f, 320f));
            CreateText(textGroup, "Txt_Title", "구름 우체국", new Vector2(0f, 95f), new Vector2(900f, 140f), uiFont, 115, FontStyle.Bold, Color.white);
            CreateText(textGroup, "Txt_Subtitle", "우표를 보고 알맞은 우체통에", new Vector2(0f, -25f), new Vector2(850f, 70f), uiFont, 44, FontStyle.Normal, Hex("#DCE4F7"));
            Text txtBestScore = CreateText(textGroup, "Txt_BestScore", "최고 기록  <color=#F9C74F>4,120</color>", new Vector2(0f, -135f), new Vector2(800f, 70f), uiFont, 46, FontStyle.Bold, Hex("#DCE4F7"));

            RectTransform btnGroup = CreateEmptyRect(canvasObj.transform, "ButtonGroup", new Vector2(0f, -560f), new Vector2(760f, 340f));
            Button btnStart = CreateTextButton(btnGroup, "Btn_Start", "게임 시작", new Vector2(0f, 75f), new Vector2(760f, 160f), roundedBoxSprite, Hex("#F9C74F"), uiFont, 62, Hex("#1E294B"));
            Button btnShop = CreateTextButton(btnGroup, "Btn_Shop", "상점", new Vector2(0f, -105f), new Vector2(760f, 130f), roundedBoxSprite, Hex("#568CE8"), uiFont, 52, Color.white);

            RectTransform settingsOverlay = CreatePanel(canvasObj.transform, "SettingsOverlay", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.65f), true);
            RectTransform settingsCard = CreatePanel(settingsOverlay, "SettingsCard", Vector2.zero, new Vector2(720f, 520f), Hex("#FBF6EA"), false);
            settingsCard.GetComponent<Image>().sprite = roundedBoxSprite;
            settingsCard.GetComponent<Image>().type = Image.Type.Sliced;
            CreateText(settingsCard, "Txt_SettingsTitle", "설정", new Vector2(0f, 160f), new Vector2(500f, 90f), uiFont, 60, FontStyle.Bold, Hex("#1E294B"));
            CreateText(settingsCard, "Txt_SoundInfo", "효과음 및 배경음 설정 영역", new Vector2(0f, 20f), new Vector2(600f, 80f), uiFont, 40, FontStyle.Normal, Hex("#4A5568"));
            Button btnCloseSettings = CreateTextButton(settingsCard, "Btn_CloseSettings", "닫기", new Vector2(0f, -140f), new Vector2(360f, 110f), roundedBoxSprite, Hex("#568CE8"), uiFont, 46, Color.white);
            settingsOverlay.gameObject.SetActive(false);

            GameObject ctrlObj = new GameObject("TitleSceneController");
            TitleSceneController controller = ctrlObj.AddComponent<TitleSceneController>();

            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("bestScoreText").objectReferenceValue = txtBestScore;
            so.FindProperty("startButton").objectReferenceValue = btnStart;
            so.FindProperty("shopButton").objectReferenceValue = btnShop;
            so.FindProperty("settingsButton").objectReferenceValue = btnSettings;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsOverlay.gameObject;
            so.FindProperty("closeSettingsButton").objectReferenceValue = btnCloseSettings;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, TitleScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[CloudPostOffice] Title 씬 생성 완료: " + TitleScenePath);
        }

        private static void EnsureProjectFolders()
        {
            string[] folders =
            {
                "Assets/Scenes",
                "Assets/Scripts",
                "Assets/Scripts/Title",
                "Assets/Scripts/Title/Editor",
                "Assets/Scripts/Shop",
                "Assets/Scripts/Play",
                "Assets/Scripts/Ending"
            };

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);
            }
        }

        private static RectTransform CreateEmptyRect(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color, bool stretchFull)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            if (stretchFull)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            else
            {
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
            }
            go.GetComponent<Image>().color = color;
            return rt;
        }

        private static Image CreateImage(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return img;
        }

        private static Text CreateText(Transform parent, string name, string content, Vector2 pos, Vector2 size, Font font, int fontSize, FontStyle style, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Text txt = go.GetComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.supportRichText = true;
            return txt;
        }

        private static Button CreateTextButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Sprite bgSprite, Color bgColor, Font font, int fontSize, Color textColor)
        {
            Image bg = CreateImage(parent, name, pos, size, bgSprite, bgColor);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            CreateText(bg.transform, "Label", label, Vector2.zero, size, font, fontSize, FontStyle.Bold, textColor);
            return btn;
        }

        private static Button CreateIconButton(Transform parent, string name, Vector2 pos, Vector2 size, Sprite bgSprite, Color bgColor, Sprite iconSprite)
        {
            Image bg = CreateImage(parent, name, pos, size, bgSprite, bgColor);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            CreateImage(bg.transform, "Icon", Vector2.zero, size * 0.65f, iconSprite, Color.white);
            return btn;
        }

        private static Font GetKoreanFont()
        {
            Font font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 48);
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        private static Sprite CreateRoundedRectSprite(int w, int h, int r)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Max(0, Mathf.Max(r - x, x - (w - 1 - r)));
                    int dy = Mathf.Max(0, Mathf.Max(r - y, y - (h - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    pixels[y * w + x] = dist <= r ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static Sprite CreateCircleSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    pixels[y * size + x] = d <= center ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateDownTriangleSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ratio = (float)y / h;
                float halfSpan = ratio * (w * 0.5f);
                float mid = w * 0.5f;
                for (int x = 0; x < w; x++)
                {
                    pixels[y * w + x] = Mathf.Abs(x - mid) <= halfSpan ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateSettingsIconSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];
            int[] rows = { h / 4, h / 2, (h * 3) / 4 };
            int[] knobs = { w / 3, (w * 2) / 3, w / 3 };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool draw = false;
                    for (int i = 0; i < 3; i++)
                    {
                        if (Mathf.Abs(y - rows[i]) <= 3 && x >= 14 && x <= w - 14) draw = true;
                        if (Vector2.Distance(new Vector2(x, y), new Vector2(knobs[i], rows[i])) <= 9f) draw = true;
                    }
                    pixels[y * w + x] = draw ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
    }
}
#endif
