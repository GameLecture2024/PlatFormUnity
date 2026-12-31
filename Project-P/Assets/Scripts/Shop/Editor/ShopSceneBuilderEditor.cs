#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CloudPostOffice.Shop;

namespace CloudPostOffice.EditorTools
{
    public static class ShopSceneBuilderEditor
    {
        private const string ShopScenePath = "Assets/Scenes/Shop.unity";

        [MenuItem("CloudPostOffice/2. Build Shop Scene")]
        public static void BuildShopScene()
        {
            EnsureFolders();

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

            Sprite roundedCardSprite = CreateRoundedRectSprite(128, 128, 32);
            Sprite roundedBtnSprite = CreateRoundedRectSprite(128, 128, 24);
            Sprite pillSprite = CreateRoundedRectSprite(256, 128, 64);
            Sprite circleSprite = CreateCircleSprite(128);
            Sprite squareSprite = CreateRoundedRectSprite(128, 128, 8);
            Sprite triangleSprite = CreateUpTriangleSprite(128, 128);
            Sprite hexagonSprite = CreateHexagonSprite(128);
            Sprite backArrowSprite = CreateBackArrowSprite(96, 96);

            Font uiFont = GetKoreanFont();

            RectTransform bg = CreatePanel(canvasObj.transform, "Background", Vector2.zero, Vector2.zero, Hex("#233368"), true);
            CreateImage(bg, "Cloud_1", new Vector2(-280f, 620f), new Vector2(520f, 140f), pillSprite, Hex("#2D417E"));
            CreateImage(bg, "Cloud_2", new Vector2(320f, 340f), new Vector2(480f, 130f), pillSprite, Hex("#2D417E"));
            CreateImage(bg, "Cloud_3", new Vector2(-260f, -100f), new Vector2(550f, 140f), pillSprite, Hex("#2D417E"));
            CreateImage(bg, "Cloud_4", new Vector2(180f, -760f), new Vector2(680f, 130f), pillSprite, Hex("#2D417E"));
            CreateImage(bg, "Moon", new Vector2(380f, 620f), new Vector2(160f, 160f), circleSprite, Hex("#FCE79C"));

            RectTransform topBar = CreateEmptyRect(canvasObj.transform, "TopBar", new Vector2(0f, 840f), new Vector2(960f, 120f));
            Button btnBack = CreateIconButton(topBar, "Btn_Back", new Vector2(-410f, 0f), new Vector2(120f, 120f), roundedBtnSprite, Hex("#568CE8"), backArrowSprite);
            CreateText(topBar, "Txt_Header", "상점", new Vector2(0f, 0f), new Vector2(360f, 100f), uiFont, 72, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            Image coinPill = CreateImage(topBar, "CoinPill", new Vector2(330f, 0f), new Vector2(280f, 96f), pillSprite, Hex("#1A2650"));
            CreateImage(coinPill.transform, "CoinIcon", new Vector2(-80f, 0f), new Vector2(56f, 56f), circleSprite, Hex("#F9C74F"));
            Text txtCoin = CreateText(coinPill.transform, "Txt_Coin", "260", new Vector2(35f, 0f), new Vector2(160f, 80f), uiFont, 50, FontStyle.Bold, Hex("#F9C74F"), TextAnchor.MiddleCenter);

            RectTransform listGroup = CreateEmptyRect(canvasObj.transform, "ItemListGroup", new Vector2(0f, -20f), new Vector2(960f, 1260f));

            var itemDefs = new[]
            {
                new { Id = "Hourglass", Name = "모래시계", Desc = "시간 5초 늘리기", Price = 120, Y = 450f, Shape = circleSprite, Color = Hex("#F47B6B") },
                new { Id = "Magnifier", Name = "돋보기", Desc = "우표 크게 보기", Price = 200, Y = 150f, Shape = squareSprite, Color = Hex("#4EBC8E") },
                new { Id = "Stamp", Name = "도장", Desc = "한 번에 두 통", Price = 350, Y = -150f, Shape = triangleSprite, Color = Hex("#F9B233") },
                new { Id = "Wings", Name = "날개", Desc = "한 번 봐주기", Price = 500, Y = -450f, Shape = hexagonSprite, Color = Hex("#9B72CF") }
            };

            GameObject ctrlObj = new GameObject("ShopSceneController");
            ShopSceneController controller = ctrlObj.AddComponent<ShopSceneController>();
            SerializedObject so = new SerializedObject(controller);
            SerializedProperty itemsProp = so.FindProperty("shopItems");
            itemsProp.arraySize = itemDefs.Length;

            for (int i = 0; i < itemDefs.Length; i++)
            {
                var def = itemDefs[i];
                Image card = CreateImage(listGroup, $"Card_{def.Id}", new Vector2(0f, def.Y), new Vector2(940f, 260f), roundedCardSprite, Hex("#FBF6EA"));
                Image iconBox = CreateImage(card.transform, "IconBox", new Vector2(-330f, 0f), new Vector2(180f, 180f), roundedBtnSprite, Hex("#E8DEC8"));
                CreateImage(iconBox.transform, "ShapeIcon", Vector2.zero, new Vector2(110f, 110f), def.Shape, def.Color);

                CreateText(card.transform, "Txt_Name", def.Name, new Vector2(-15f, 42f), new Vector2(390f, 70f), uiFont, 54, FontStyle.Bold, Hex("#1E294B"), TextAnchor.MiddleLeft);
                CreateText(card.transform, "Txt_Desc", def.Desc, new Vector2(-15f, -38f), new Vector2(390f, 56f), uiFont, 36, FontStyle.Normal, Hex("#4A5568"), TextAnchor.MiddleLeft);

                bool canAfford = 260 >= def.Price;
                Color btnColor = canAfford ? Hex("#F9C74F") : Hex("#8A94A6");
                Color btnTxtColor = canAfford ? Hex("#1E294B") : Color.white;
                string btnLabel = canAfford ? def.Price.ToString() : "동전 부족\n" + def.Price.ToString();
                int btnFontSize = canAfford ? 46 : 32;

                Image buyBg = CreateImage(card.transform, "Btn_Buy", new Vector2(315f, 0f), new Vector2(230f, 110f), roundedBtnSprite, btnColor);
                Button buyBtn = buyBg.gameObject.AddComponent<Button>();
                buyBtn.targetGraphic = buyBg;
                Text buyTxt = CreateText(buyBg.transform, "Label", btnLabel, Vector2.zero, new Vector2(210f, 100f), uiFont, btnFontSize, FontStyle.Bold, btnTxtColor, TextAnchor.MiddleCenter);

                SerializedProperty elem = itemsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("itemId").stringValue = def.Id;
                elem.FindPropertyRelative("itemName").stringValue = def.Name;
                elem.FindPropertyRelative("price").intValue = def.Price;
                elem.FindPropertyRelative("buyButton").objectReferenceValue = buyBtn;
                elem.FindPropertyRelative("buyButtonImage").objectReferenceValue = buyBg;
                elem.FindPropertyRelative("buyButtonText").objectReferenceValue = buyTxt;
            }

            RectTransform bottomBar = CreateEmptyRect(canvasObj.transform, "BottomBar", new Vector2(0f, -790f), new Vector2(940f, 160f));
            Button btnStart = CreateTextButton(bottomBar, "Btn_Start", "게임 시작", Vector2.zero, new Vector2(940f, 160f), roundedBtnSprite, Hex("#F9C74F"), uiFont, 62, Hex("#1E294B"));

            so.FindProperty("coinText").objectReferenceValue = txtCoin;
            so.FindProperty("backButton").objectReferenceValue = btnBack;
            so.FindProperty("startGameButton").objectReferenceValue = btnStart;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ShopScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[CloudPostOffice] Shop 씬 생성 완료: " + ShopScenePath);
        }

        private static void EnsureFolders()
        {
            string[] folders = { "Assets/Scenes", "Assets/Scripts/Shop", "Assets/Scripts/Shop/Editor" };
            foreach (string f in folders)
                if (!Directory.Exists(f)) Directory.CreateDirectory(f);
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

        private static Text CreateText(Transform parent, string name, string content, Vector2 pos, Vector2 size, Font font, int fontSize, FontStyle style, Color color, TextAnchor align)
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
            txt.alignment = align;
            return txt;
        }

        private static Button CreateTextButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Sprite bgSprite, Color bgColor, Font font, int fontSize, Color textColor)
        {
            Image bg = CreateImage(parent, name, pos, size, bgSprite, bgColor);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            CreateText(bg.transform, "Label", label, Vector2.zero, size, font, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            return btn;
        }

        private static Button CreateIconButton(Transform parent, string name, Vector2 pos, Vector2 size, Sprite bgSprite, Color bgColor, Sprite iconSprite)
        {
            Image bg = CreateImage(parent, name, pos, size, bgSprite, bgColor);
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            CreateImage(bg.transform, "Icon", Vector2.zero, size * 0.6f, iconSprite, Color.white);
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
                    pixels[y * w + x] = Mathf.Sqrt(dx * dx + dy * dy) <= r ? Color.white : Color.clear;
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
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) <= center ? Color.white : Color.clear;
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateUpTriangleSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ratio = 1f - ((float)y / h);
                float halfSpan = ratio * (w * 0.5f);
                float mid = w * 0.5f;
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = Mathf.Abs(x - mid) <= halfSpan ? Color.white : Color.clear;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateHexagonSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float r = size * 0.48f;
            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x - cx);
                    float py = Mathf.Abs(y - cy);
                    bool inside = (py <= r * 0.866f) && (px * 0.866f + py * 0.5f <= r * 0.866f);
                    pixels[y * size + x] = inside ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateBackArrowSprite(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];
            Vector2 top = new Vector2(w * 0.65f, h * 0.8f);
            Vector2 mid = new Vector2(w * 0.3f, h * 0.5f);
            Vector2 bot = new Vector2(w * 0.65f, h * 0.2f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float d1 = DistToSegment(p, top, mid);
                    float d2 = DistToSegment(p, mid, bot);
                    pixels[y * w + x] = (d1 <= 5f || d2 <= 5f) ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
#endif
