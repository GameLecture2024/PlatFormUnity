using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.IO;

public class Airplane5VariantsBuilderEditor : EditorWindow
{
    private struct VariantSpec
    {
        public string id;
        public string displayName;
        public string desc;
        public float maxSpeed, accel, drag, takeoff, pitch, lift, gravity;
        public Color bodyColor, wingColor, accentColor;
        public Vector3 bodyScale, wingScale, wingOffset, tailScale, tailOffset, noseScale, noseOffset;
        public string bodyShape, noseShape;
        public bool hasBiplaneWing, hasUnderEngine;
    }

    [MenuItem("Tools/Airplane 2D Sim/Build 5 Airplane Variants & Selection UI")]
    public static void BuildAll()
    {
        AddTagIfNotExists("Runway");

        EnsureFolder("Assets", "Data");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets/Prefabs", "Variants");
        EnsureFolder("Assets", "GeneratedSprites");

        Sprite sprSquare = GetOrCreateShapeSprite("Square");
        Sprite sprTriangle = GetOrCreateShapeSprite("Triangle");
        Sprite sprCircle = GetOrCreateShapeSprite("Circle");
        Sprite sprCapsule = GetOrCreateShapeSprite("Capsule");

        DestroyIfExists("Runway");
        DestroyIfExists("Airplane");
        DestroyIfExists("SelectionCanvas");
        DestroyIfExists("AirplaneSelectionManager");
        DestroyIfExists("EventSystem");

        // 1. 활주로(Runway) 게임오브젝트 생성 및 컴포넌트 부착
        GameObject runway = new GameObject("Runway");
        Undo.RegisterCreatedObjectUndo(runway, "Create Runway");
        runway.tag = "Runway";
        runway.transform.position = new Vector3(180f, -2f, 0f);
        runway.transform.localScale = new Vector3(420f, 1f, 1f);
        SpriteRenderer rSR = runway.AddComponent<SpriteRenderer>();
        rSR.sprite = sprSquare;
        rSR.color = new Color32(55, 55, 60, 255);
        runway.AddComponent<BoxCollider2D>();

        // 2. BaseAirplane 프리팹 생성 (물리/콜라이더/기본 외형 파츠 구성)
        GameObject baseObj = new GameObject("BaseAirplane");
        Rigidbody2D rb = baseObj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        BoxCollider2D col = baseObj.AddComponent<BoxCollider2D>();
        col.size = new Vector2(2.2f, 0.7f);

        CreateChildPart(baseObj.transform, "Fuselage", sprSquare, Vector3.zero, new Vector3(2f, 0.5f, 1f), Color.white, 1);
        CreateChildPart(baseObj.transform, "Nose", sprTriangle, new Vector3(1.2f, 0f, 0f), new Vector3(0.6f, 0.5f, 1f), Color.gray, 1, -90f);
        CreateChildPart(baseObj.transform, "Wing", sprSquare, new Vector3(0.1f, -0.05f, 0f), new Vector3(0.9f, 0.18f, 1f), Color.blue, 2);
        CreateChildPart(baseObj.transform, "Tail", sprTriangle, new Vector3(-0.9f, 0.35f, 0f), new Vector3(0.45f, 0.55f, 1f), Color.blue, 0);
        CreateChildPart(baseObj.transform, "Cockpit", sprCapsule, new Vector3(0.45f, 0.25f, 0f), new Vector3(0.65f, 0.28f, 1f), new Color32(180, 235, 255, 255), 2);

        string basePrefabPath = "Assets/Prefabs/BaseAirplane.prefab";
        GameObject basePrefabAsset = PrefabUtility.SaveAsPrefabAsset(baseObj, basePrefabPath);
        DestroyImmediate(baseObj);

        // 3. 5개 기종 데이터 및 Prefab Variant 생성 (각 기종별 파생 컨트롤러 부착)
        VariantSpec[] specs = new VariantSpec[]
        {
            new VariantSpec {
                id = "Trainer", displayName = "1. 훈련용 경비행기", desc = "[자동 수평 복원] 방향키를 놓으면 수평 자세로 자동 복귀하는 입문기",
                maxSpeed = 20f, accel = 8f, drag = 3.2f, takeoff = 9f, pitch = 75f, lift = 0.9f, gravity = 1.0f,
                bodyColor = new Color32(250, 210, 60, 255), wingColor = Color.white, accentColor = new Color32(40, 40, 40, 255),
                bodyShape = "Square", noseShape = "Circle",
                bodyScale = new Vector3(1.8f, 0.55f, 1f), noseScale = new Vector3(0.55f, 0.55f, 1f), noseOffset = new Vector3(0.95f, 0f, 0f),
                wingScale = new Vector3(1.1f, 0.16f, 1f), wingOffset = new Vector3(0.1f, 0.32f, 0f),
                tailScale = new Vector3(0.45f, 0.5f, 1f), tailOffset = new Vector3(-0.8f, 0.38f, 0f),
                hasBiplaneWing = false, hasUnderEngine = false
            },
            new VariantSpec {
                id = "Stunt", displayName = "2. 곡예 비행기", desc = "[360도 공중 루프] 각도 제한 없이 공중제비가 가능한 복엽 곡예기",
                maxSpeed = 26f, accel = 14f, drag = 3.8f, takeoff = 11f, pitch = 145f, lift = 0.85f, gravity = 1.1f,
                bodyColor = new Color32(225, 50, 50, 255), wingColor = Color.white, accentColor = new Color32(30, 30, 30, 255),
                bodyShape = "Capsule", noseShape = "Triangle",
                bodyScale = new Vector3(1.9f, 0.52f, 1f), noseScale = new Vector3(0.55f, 0.5f, 1f), noseOffset = new Vector3(1.15f, 0f, 0f),
                wingScale = new Vector3(0.85f, 0.14f, 1f), wingOffset = new Vector3(0.15f, -0.05f, 0f),
                tailScale = new Vector3(0.4f, 0.55f, 1f), tailOffset = new Vector3(-0.85f, 0.35f, 0f),
                hasBiplaneWing = true, hasUnderEngine = false
            },
            new VariantSpec {
                id = "Airliner", displayName = "3. 대형 여객기", desc = "[엔진 스풀업 관성] 출력이 서서히 오르고 묵직하게 비행하는 대형기",
                maxSpeed = 34f, accel = 10.5f, drag = 2.8f, takeoff = 19f, pitch = 55f, lift = 0.65f, gravity = 1.6f,
                bodyColor = new Color32(240, 245, 255, 255), wingColor = new Color32(45, 110, 210, 255), accentColor = new Color32(30, 70, 150, 255),
                bodyShape = "Capsule", noseShape = "Circle",
                bodyScale = new Vector3(3.4f, 0.72f, 1f), noseScale = new Vector3(0.75f, 0.72f, 1f), noseOffset = new Vector3(1.7f, -0.02f, 0f),
                wingScale = new Vector3(1.4f, 0.22f, 1f), wingOffset = new Vector3(-0.1f, -0.15f, 0f),
                tailScale = new Vector3(0.7f, 0.9f, 1f), tailOffset = new Vector3(-1.45f, 0.55f, 0f),
                hasBiplaneWing = false, hasUnderEngine = true
            },
            new VariantSpec {
                id = "Fighter", displayName = "4. 초음속 전투기", desc = "[애프터버너 부스트] Space 1.2초 이상 홀드 시 폭발적 가속 점화",
                maxSpeed = 42f, accel = 20f, drag = 4.2f, takeoff = 16f, pitch = 115f, lift = 0.75f, gravity = 1.35f,
                bodyColor = new Color32(85, 95, 110, 255), wingColor = new Color32(60, 68, 80, 255), accentColor = new Color32(255, 120, 30, 255),
                bodyShape = "Square", noseShape = "Triangle",
                bodyScale = new Vector3(2.5f, 0.42f, 1f), noseScale = new Vector3(1.1f, 0.42f, 1f), noseOffset = new Vector3(1.75f, 0f, 0f),
                wingScale = new Vector3(1.35f, 0.15f, 1f), wingOffset = new Vector3(-0.25f, -0.05f, 0f),
                tailScale = new Vector3(0.6f, 0.7f, 1f), tailOffset = new Vector3(-1.1f, 0.42f, 0f),
                hasBiplaneWing = false, hasUnderEngine = true
            },
            new VariantSpec {
                id = "Glider", displayName = "5. 글라이더", desc = "[위치에너지 활공] 하강 시 가속하고 상승 시 양력으로 길게 활공",
                maxSpeed = 24f, accel = 6f, drag = 1.4f, takeoff = 7f, pitch = 80f, lift = 1.15f, gravity = 0.55f,
                bodyColor = new Color32(220, 248, 255, 255), wingColor = new Color32(90, 190, 250, 255), accentColor = Color.white,
                bodyShape = "Capsule", noseShape = "Circle",
                bodyScale = new Vector3(2.4f, 0.32f, 1f), noseScale = new Vector3(0.35f, 0.32f, 1f), noseOffset = new Vector3(1.2f, 0f, 0f),
                wingScale = new Vector3(2.1f, 0.12f, 1f), wingOffset = new Vector3(0.15f, 0.12f, 0f),
                tailScale = new Vector3(0.35f, 0.55f, 1f), tailOffset = new Vector3(-1.1f, 0.32f, 0f),
                hasBiplaneWing = false, hasUnderEngine = false
            }
        };

        GameObject[] variantPrefabs = new GameObject[specs.Length];

        for (int i = 0; i < specs.Length; i++)
        {
            VariantSpec s = specs[i];

            string soPath = $"Assets/Data/AirplaneData_{s.id}.asset";
            AirplaneDataSO so = AssetDatabase.LoadAssetAtPath<AirplaneDataSO>(soPath);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<AirplaneDataSO>();
                AssetDatabase.CreateAsset(so, soPath);
            }
            so.airplaneName = s.displayName;
            so.description = s.desc;
            so.maxSpeed = s.maxSpeed;
            so.acceleration = s.accel;
            so.dragOnGround = s.drag;
            so.takeoffSpeed = s.takeoff;
            so.pitchSpeed = s.pitch;
            so.liftForce = s.lift;
            so.gravityScaleValue = s.gravity;
            EditorUtility.SetDirty(so);

            GameObject variantInstance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefabAsset);
            variantInstance.name = $"Airplane_{s.id}";

            AirplaneBaseController ctrl = AttachDerivedController(variantInstance, s.id);
            ctrl.airplaneData = so;

            BoxCollider2D vCol = variantInstance.GetComponent<BoxCollider2D>();
            vCol.size = new Vector2(s.bodyScale.x + s.noseScale.x * 0.5f, Mathf.Max(s.bodyScale.y, 0.55f));

            Transform fuselage = variantInstance.transform.Find("Fuselage");
            fuselage.GetComponent<SpriteRenderer>().sprite = s.bodyShape == "Capsule" ? sprCapsule : sprSquare;
            fuselage.GetComponent<SpriteRenderer>().color = s.bodyColor;
            fuselage.localScale = s.bodyScale;

            Transform nose = variantInstance.transform.Find("Nose");
            nose.GetComponent<SpriteRenderer>().sprite = s.noseShape == "Triangle" ? sprTriangle : sprCircle;
            nose.GetComponent<SpriteRenderer>().color = s.accentColor;
            nose.localPosition = s.noseOffset;
            nose.localScale = s.noseScale;
            nose.localRotation = s.noseShape == "Triangle" ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.identity;

            Transform wing = variantInstance.transform.Find("Wing");
            wing.GetComponent<SpriteRenderer>().color = s.wingColor;
            wing.localPosition = s.wingOffset;
            wing.localScale = s.wingScale;

            Transform tail = variantInstance.transform.Find("Tail");
            tail.GetComponent<SpriteRenderer>().color = s.wingColor;
            tail.localPosition = s.tailOffset;
            tail.localScale = s.tailScale;

            Transform cockpit = variantInstance.transform.Find("Cockpit");
            cockpit.localPosition = new Vector3(s.bodyScale.x * 0.22f, s.bodyScale.y * 0.45f, 0f);

            if (s.hasBiplaneWing)
            {
                CreateChildPart(variantInstance.transform, "UpperWing", sprSquare,
                    s.wingOffset + new Vector3(0.05f, 0.48f, 0f), s.wingScale, s.wingColor, 2);
            }
            if (s.hasUnderEngine)
            {
                CreateChildPart(variantInstance.transform, "UnderEngine", sprCapsule,
                    s.wingOffset + new Vector3(0.1f, -0.22f, 0f), new Vector3(0.65f, 0.22f, 1f), s.accentColor, 3);
            }

            string variantPath = $"Assets/Prefabs/Variants/Airplane_{s.id}.prefab";
            variantPrefabs[i] = PrefabUtility.SaveAsPrefabAsset(variantInstance, variantPath);
            DestroyImmediate(variantInstance);
        }

        // 4. Main Camera 컴포넌트 부착 및 설정
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            mainCam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        mainCam.orthographic = true;
        mainCam.orthographicSize = 6f;
        mainCam.transform.position = new Vector3(4f, 1.5f, -10f);

        SideViewCameraFollow camFollow = mainCam.GetComponent<SideViewCameraFollow>();
        if (camFollow == null) camFollow = mainCam.gameObject.AddComponent<SideViewCameraFollow>();
        camFollow.offset = new Vector3(4f, 1.5f, -10f);
        camFollow.smoothSpeed = 8f;

        // 5. 출발 전 선택 UI(Canvas) 및 AirplaneSelectionManager 씬 오브젝트 생성
        CreateSelectionUIAndManager(specs, variantPrefabs, camFollow);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Airplane 2D Sim] 씬 게임오브젝트, 컴포넌트 부착, 5종 Prefab Variant, Data SO 및 선택 UI 생성이 완료되었습니다!");
    }

    private static AirplaneBaseController AttachDerivedController(GameObject target, string id)
    {
        switch (id)
        {
            case "Trainer": return target.AddComponent<TrainerAirplaneController>();
            case "Stunt": return target.AddComponent<StuntAirplaneController>();
            case "Airliner": return target.AddComponent<AirlinerAirplaneController>();
            case "Fighter": return target.AddComponent<FighterAirplaneController>();
            case "Glider": return target.AddComponent<GliderAirplaneController>();
            default: return target.AddComponent<TrainerAirplaneController>();
        }
    }

    private static void CreateSelectionUIAndManager(VariantSpec[] specs, GameObject[] variantPrefabs, SideViewCameraFollow camFollow)
    {
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        GameObject canvasObj = new GameObject("SelectionCanvas");
        Undo.RegisterCreatedObjectUndo(canvasObj, "Create SelectionCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject panel = new GameObject("SelectionPanel");
        panel.transform.SetParent(canvasObj.transform, false);
        Image panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0.08f, 0.1f, 0.15f, 0.82f);
        RectTransform panelRT = panel.GetComponent<RectTransform>();
        panelRT.anchorMin = new Vector2(0.1f, 0.52f);
        panelRT.anchorMax = new Vector2(0.9f, 0.94f);
        panelRT.offsetMin = Vector2.zero;
        panelRT.offsetMax = Vector2.zero;

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject infoObj = new GameObject("InfoText");
        infoObj.transform.SetParent(panel.transform, false);
        Text infoText = infoObj.AddComponent<Text>();
        infoText.font = defaultFont;
        infoText.fontSize = 20;
        infoText.alignment = TextAnchor.MiddleCenter;
        infoText.color = Color.white;
        infoText.supportRichText = true;
        RectTransform infoRT = infoObj.GetComponent<RectTransform>();
        infoRT.anchorMin = new Vector2(0.05f, 0.25f);
        infoRT.anchorMax = new Vector2(0.95f, 0.62f);
        infoRT.offsetMin = Vector2.zero;
        infoRT.offsetMax = Vector2.zero;

        Button startBtn = CreateUIButton(panel.transform, "StartFlightButton", "이 기체로 활주 시작 (START)", defaultFont,
            new Vector2(0.3f, 0.04f), new Vector2(0.7f, 0.22f), new Color32(45, 165, 85, 255));

        GameObject mgrObj = new GameObject("AirplaneSelectionManager");
        Undo.RegisterCreatedObjectUndo(mgrObj, "Create AirplaneSelectionManager");
        AirplaneSelectionManager mgr = mgrObj.AddComponent<AirplaneSelectionManager>();
        mgr.airplanePrefabs = variantPrefabs;
        mgr.spawnPosition = new Vector3(0f, -0.8f, 0f);
        mgr.cameraFollow = camFollow;
        mgr.selectionPanel = panel;
        mgr.selectedInfoText = infoText;
        mgr.startFlightButton = startBtn;

        for (int i = 0; i < specs.Length; i++)
        {
            float minX = 0.03f + i * 0.19f;
            float maxX = minX + 0.18f;
            Button btn = CreateUIButton(panel.transform, $"Btn_{specs[i].id}", specs[i].displayName, defaultFont,
                new Vector2(minX, 0.68f), new Vector2(maxX, 0.92f), new Color32(55, 85, 130, 255));

            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(btn.onClick, mgr.SelectAirplane, i);
        }

        Selection.activeGameObject = mgrObj;
    }

    private static Button CreateUIButton(Transform parent, string name, string label, Font font, Vector2 anchorMin, Vector2 anchorMax, Color bgColor)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent, false);
        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;
        Button btn = btnObj.AddComponent<Button>();

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(btnObj.transform, false);
        Text txt = txtObj.AddComponent<Text>();
        txt.font = font;
        txt.text = label;
        txt.fontSize = 17;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        RectTransform txtRT = txtObj.GetComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = Vector2.zero;
        txtRT.offsetMax = Vector2.zero;

        return btn;
    }

    private static void CreateChildPart(Transform parent, string name, Sprite sprite, Vector3 pos, Vector3 scale, Color color, int order, float zRot = 0f)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        part.transform.localRotation = Quaternion.Euler(0f, 0f, zRot);

        SpriteRenderer sr = part.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
    }

    private static Sprite GetOrCreateShapeSprite(string shape)
    {
        string path = $"Assets/GeneratedSprites/Shape_{shape}.png";
        if (!File.Exists(path))
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size;
                    float ny = (y + 0.5f) / size;
                    bool inside = false;

                    if (shape == "Square") inside = true;
                    else if (shape == "Circle")
                    {
                        float dx = nx - 0.5f, dy = ny - 0.5f;
                        inside = (dx * dx + dy * dy) <= 0.24f;
                    }
                    else if (shape == "Triangle")
                    {
                        inside = ny <= (1f - Mathf.Abs(nx - 0.5f) * 2f);
                    }
                    else if (shape == "Capsule")
                    {
                        if (nx >= 0.25f && nx <= 0.75f) inside = true;
                        else
                        {
                            float cx = nx < 0.25f ? 0.25f : 0.75f;
                            float dx = (nx - cx) * 2f, dy = (ny - 0.5f) * 2f;
                            inside = (dx * dx + dy * dy) <= 1f;
                        }
                    }
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);

            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spritePixelsPerUnit = size;
                imp.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void AddTagIfNotExists(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        for (int i = 0; i < tagsProp.arraySize; i++)
            if (tagsProp.GetArrayElementAtIndex(i).stringValue.Equals(tagName)) return;

        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }

    private static void EnsureFolder(string parent, string folderName)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{folderName}"))
            AssetDatabase.CreateFolder(parent, folderName);
    }

    private static void DestroyIfExists(string name)
    {
        GameObject obj = GameObject.Find(name);
        if (obj != null) Undo.DestroyObjectImmediate(obj);
    }
}
