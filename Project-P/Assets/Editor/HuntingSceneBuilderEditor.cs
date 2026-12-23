#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class HuntingSceneBuilderEditor
{
    private const string EntityFolder = "Assets/Prefabs/Entity";

    [MenuItem("Tools/Hunting Game/2. Build Environment & Periodic Spawner Scene")]
    public static void BuildHuntingScene()
    {
        EnsurePrefabsReady();

        Sprite squareSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Sprite circleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // 1. 카메라 설정
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            mainCam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        mainCam.orthographic = true;
        mainCam.orthographicSize = 11f;
        mainCam.backgroundColor = new Color(0.18f, 0.34f, 0.2f);
        mainCam.transform.position = new Vector3(0f, 0f, -10f);

        // 2. 기존 환경 및 스포너 정리 후 재생성
        RemoveExistingObject("Environment_Root");
        RemoveExistingObject("HerbivoreSpawner");

        GameObject envRoot = new GameObject("Environment_Root");

        // 외곽 경계 벽 (충돌 가능)
        CreateBoxColliderObject(envRoot.transform, "Boundary_Top", squareSprite,
            new Vector2(0f, 12.5f), new Vector2(42f, 1.5f), new Color(0.28f, 0.22f, 0.16f), false, 1);
        CreateBoxColliderObject(envRoot.transform, "Boundary_Bottom", squareSprite,
            new Vector2(0f, -12.5f), new Vector2(42f, 1.5f), new Color(0.28f, 0.22f, 0.16f), false, 1);
        CreateBoxColliderObject(envRoot.transform, "Boundary_Left", squareSprite,
            new Vector2(-20.5f, 0f), new Vector2(1.5f, 26.5f), new Color(0.28f, 0.22f, 0.16f), false, 1);
        CreateBoxColliderObject(envRoot.transform, "Boundary_Right", squareSprite,
            new Vector2(20.5f, 0f), new Vector2(1.5f, 26.5f), new Color(0.28f, 0.22f, 0.16f), false, 1);

        // 물가 연못 (Swim 특성 감지용 Trigger 영역)
        GameObject pond = CreateCircleColliderObject(envRoot.transform, "Water_Pond", circleSprite,
            new Vector2(6f, -3.5f), 6.5f, new Color(0.18f, 0.55f, 0.85f, 0.75f), true, -2);
        EnsureTag("Water");
        pond.tag = "Water";

        // 바위 및 나무 장애물 (2D 기본 도형 + 충돌 가능 Collider2D)
        Vector2[] rockPositions =
        {
            new Vector2(-8f, 5f),
            new Vector2(-3f, -6f),
            new Vector2(11f, 6f),
            new Vector2(-13f, -3f),
            new Vector2(2f, 7f)
        };
        for (int i = 0; i < rockPositions.Length; i++)
        {
            CreateCircleColliderObject(envRoot.transform, "Rock_Obstacle_" + (i + 1), circleSprite,
                rockPositions[i], 1.6f + (i % 2) * 0.4f, new Color(0.45f, 0.47f, 0.5f), false, 1);
        }

        Vector2[] treePositions =
        {
            new Vector2(-12f, 7f),
            new Vector2(14f, -7f),
            new Vector2(-5f, 1.5f),
            new Vector2(8f, 2.5f)
        };
        for (int i = 0; i < treePositions.Length; i++)
        {
            CreateBoxColliderObject(envRoot.transform, "Tree_Obstacle_" + (i + 1), squareSprite,
                treePositions[i], new Vector2(1.4f, 1.4f), new Color(0.12f, 0.48f, 0.18f), false, 2);
        }

        // 3. Player 배치 확인 및 생성
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        GameObject bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EntityFolder + "/Bullet.prefab");
        if (player == null)
        {
            player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = Vector3.zero;

            var sr = player.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(0.2f, 0.85f, 0.35f);
            sr.sortingOrder = 3;

            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            var col = player.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.9f, 0.9f);

            var hunter = player.AddComponent<PlayerHunter2D>();
            SerializedObject playerSo = new SerializedObject(hunter);
            playerSo.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
            playerSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // 4. 주기적 초식동물 스포너 생성 및 Assets/Prefabs/Entity 프리팹 자동 연결
        GameObject spawnerObj = new GameObject("HerbivoreSpawner");
        HerbivoreSpawner2D spawner = spawnerObj.AddComponent<HerbivoreSpawner2D>();

        string[] prefabNames =
        {
            "Herbivore_Rabbit",
            "Herbivore_Deer",
            "Herbivore_Elephant",
            "Herbivore_Swim_Hippo",
            "Herbivore_Fly_Crane"
        };

        List<GameObject> loadedPrefabs = new List<GameObject>();
        for (int i = 0; i < prefabNames.Length; i++)
        {
            string assetPath = EntityFolder + "/" + prefabNames[i] + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab != null)
            {
                loadedPrefabs.Add(prefab);
            }
        }

        SerializedObject spawnerSo = new SerializedObject(spawner);
        SerializedProperty listProp = spawnerSo.FindProperty("herbivorePrefabs");
        listProp.ClearArray();
        for (int i = 0; i < loadedPrefabs.Count; i++)
        {
            listProp.InsertArrayElementAtIndex(i);
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = loadedPrefabs[i];
        }
        spawnerSo.ApplyModifiedPropertiesWithoutUndo();

        Selection.activeGameObject = spawnerObj;
        Debug.Log("[HuntingSceneBuilder] 충돌 가능한 2D 기본 환경 오브젝트와 주기적 초식동물 스포너(" + loadedPrefabs.Count + "종 연결) 배치가 완료되었습니다.");
    }

    private static void EnsurePrefabsReady()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(EntityFolder + "/Herbivore_Rabbit.prefab") == null)
        {
            EntityPrefabGeneratorEditor.GenerateMissingEntityPrefabs();
        }
    }

    private static GameObject CreateBoxColliderObject(
        Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, bool isTrigger, int sortingOrder)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.transform.localScale = new Vector3(size.x, size.y, 1f);

        var sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        var rb = obj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;

        var col = obj.AddComponent<BoxCollider2D>();
        col.isTrigger = isTrigger;
        return obj;
    }

    private static GameObject CreateCircleColliderObject(
        Transform parent, string name, Sprite sprite, Vector2 pos, float diameter, Color color, bool isTrigger, int sortingOrder)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.transform.localScale = new Vector3(diameter, diameter, 1f);

        var sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        var rb = obj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;

        var col = obj.AddComponent<CircleCollider2D>();
        col.isTrigger = isTrigger;
        return obj;
    }

    private static void RemoveExistingObject(string objName)
    {
        GameObject existing = GameObject.Find(objName);
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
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
#endif
