#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class MassShiftBreakerSceneBuilder
{
    private static Sprite cachedCircleSprite;
    private static Sprite cachedSquareSprite;

    [MenuItem("Tools/Mass-Shift Breaker/Build Test Scene")]
    public static void BuildScene()
    {
        // 실행 취소(Undo) 그룹 등록
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Build Mass-Shift Breaker Scene");
        int undoGroup = Undo.GetCurrentGroup();

        // 1. 런타임 스크립트(MassShiftBreakerCore) 타입 검색
        Type coreScriptType = FindTypeByName("MassShiftBreakerCore");
        if (coreScriptType == null)
        {
            Debug.LogError("[SceneBuilder] 'MassShiftBreakerCore.cs' 스크립트를 찾을 수 없습니다. 먼저 프로젝트에 스크립트를 추가하고 컴파일을 완료하세요.");
            return;
        }

        // 2. Main Camera 설정
        SetupMainCamera();

        // 3. 플레이어 코어 (Player) 생성
        GameObject player = CreateSpriteObject("Player", true, new Vector3(0f, 0f, 0f), new Vector3(0.8f, 0.8f, 1f), Color.cyan);
        CircleCollider2D playerCol = Undo.AddComponent<CircleCollider2D>(player);
        playerCol.radius = 0.5f;
        Rigidbody2D playerRb = Undo.AddComponent<Rigidbody2D>(player);
        playerRb.bodyType = RigidbodyType2D.Dynamic;
        playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        AddCoreComponent(player, coreScriptType, "Player");

        // 4. 아레나 외벽 (ArenaWalls) 생성
        GameObject arenaWalls = new GameObject("ArenaWalls");
        Undo.RegisterCreatedObjectUndo(arenaWalls, "Create ArenaWalls");
        arenaWalls.transform.position = Vector3.zero;

        CreateWall(arenaWalls.transform, "Wall_Top", new Vector3(0f, 5.2f, 0f), new Vector3(18f, 0.5f, 1f));
        CreateWall(arenaWalls.transform, "Wall_Bottom", new Vector3(0f, -5.2f, 0f), new Vector3(18f, 0.5f, 1f));
        CreateWall(arenaWalls.transform, "Wall_Left", new Vector3(-9.1f, 0f, 0f), new Vector3(0.5f, 11f, 1f));
        CreateWall(arenaWalls.transform, "Wall_Right", new Vector3(9.1f, 0f, 0f), new Vector3(0.5f, 11f, 1f));

        // 5. 일반 범퍼 (PinballBumper) 생성
        GameObject bumper = CreateSpriteObject("Bumper_01", true, new Vector3(-3f, 1.5f, 0f), new Vector3(1.2f, 1.2f, 1f), Color.yellow);
        Undo.AddComponent<CircleCollider2D>(bumper);
        Rigidbody2D bumperRb = Undo.AddComponent<Rigidbody2D>(bumper);
        bumperRb.bodyType = RigidbodyType2D.Static;
        AddCoreComponent(bumper, coreScriptType, "PinballBumper");

        // 6. 중장갑 코어 타겟 (ArmoredTarget) 생성
        GameObject target = CreateSpriteObject("Target_01", false, new Vector3(3f, 1.5f, 0f), new Vector3(1.3f, 1.3f, 1f), Color.red);
        Undo.AddComponent<BoxCollider2D>(target);
        Rigidbody2D targetRb = Undo.AddComponent<Rigidbody2D>(target);
        targetRb.bodyType = RigidbodyType2D.Dynamic;
        targetRb.mass = 8f;
        targetRb.gravityScale = 0f;
        AddCoreComponent(target, coreScriptType, "ArmoredTarget");

        // 7. 반발 가속 게이트 (AccelGate) 생성
        Color greenTransparent = new Color(0f, 1f, 0f, 0.4f);
        GameObject accelGate = CreateSpriteObject("AccelGate_01", false, new Vector3(0f, -2f, 0f), new Vector3(2.5f, 0.8f, 1f), greenTransparent);
        BoxCollider2D gateCol = Undo.AddComponent<BoxCollider2D>(accelGate);
        gateCol.isTrigger = true;
        Rigidbody2D gateRb = Undo.AddComponent<Rigidbody2D>(accelGate);
        gateRb.bodyType = RigidbodyType2D.Kinematic;
        AddCoreComponent(accelGate, coreScriptType, "AccelGate");

        // 8. 중력 역전 구역 (AntiGravityZone) 생성
        Color purpleTransparent = new Color(0.6f, 0.2f, 1f, 0.35f);
        GameObject antiGravity = CreateSpriteObject("AntiGravityZone_01", false, new Vector3(4.5f, -1.5f, 0f), new Vector3(4f, 4f, 1f), purpleTransparent);
        BoxCollider2D gravityCol = Undo.AddComponent<BoxCollider2D>(antiGravity);
        gravityCol.isTrigger = true;
        Rigidbody2D gravityRb = Undo.AddComponent<Rigidbody2D>(antiGravity);
        gravityRb.bodyType = RigidbodyType2D.Static;
        AddCoreComponent(antiGravity, coreScriptType, "AntiGravityZone");

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = player;

        Debug.Log("[SceneBuilder] Mass-Shift Breaker 씬 오브젝트 생성이 완료되었습니다!");
    }

    private static void SetupMainCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = Undo.AddComponent<Camera>(camObj);
            Undo.AddComponent<AudioListener>(camObj);
            Undo.RegisterCreatedObjectUndo(camObj, "Create Main Camera");
        }

        Undo.RecordObject(cam.transform, "Configure Main Camera Transform");
        Undo.RecordObject(cam, "Configure Main Camera");
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.orthographic = true;
        cam.orthographicSize = 5f;
    }

    private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        GameObject wall = CreateSpriteObject(name, false, pos, scale, Color.gray);
        wall.transform.SetParent(parent, false);
        BoxCollider2D col = Undo.AddComponent<BoxCollider2D>(wall);
        col.isTrigger = false;
    }

    private static GameObject CreateSpriteObject(string name, bool isCircle, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject obj = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(obj, "Create " + name);

        obj.transform.position = pos;
        obj.transform.localScale = scale;

        SpriteRenderer sr = Undo.AddComponent<SpriteRenderer>(obj);
        sr.sprite = isCircle ? GetCircleSprite() : GetSquareSprite();
        sr.color = color;

        return obj;
    }

    private static void AddCoreComponent(GameObject target, Type scriptType, string roleEnumName)
    {
        Component comp = Undo.AddComponent(target, scriptType);
        SerializedObject so = new SerializedObject(comp);

        // role 또는 objectRole 등 Enum 필드 자동 탐색 및 값 할당
        SerializedProperty prop = so.GetIterator();
        while (prop.NextVisible(true))
        {
            if (prop.propertyType == SerializedPropertyType.Enum)
            {
                for (int i = 0; i < prop.enumNames.Length; i++)
                {
                    if (string.Equals(prop.enumNames[i], roleEnumName, StringComparison.OrdinalIgnoreCase))
                    {
                        prop.enumValueIndex = i;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        return;
                    }
                }
            }
        }
    }

    private static Type FindTypeByName(string typeName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(typeName);
            if (type != null) return type;

            foreach (var t in assembly.GetTypes())
            {
                if (t.Name == typeName) return t;
            }
        }
        return null;
    }

    // 런타임 메모리 상에서 기본 2D Circle 스프라이트 생성
    private static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null) return cachedCircleSprite;

        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = (size - 1) * 0.5f;
        float radius = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01(radius - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedCircleSprite.name = "GeneratedCircleSprite";
        return cachedCircleSprite;
    }

    // 런타임 메모리 상에서 기본 2D Square 스프라이트 생성
    private static Sprite GetSquareSprite()
    {
        if (cachedSquareSprite != null) return cachedSquareSprite;

        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();

        cachedSquareSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        cachedSquareSprite.name = "GeneratedSquareSprite";
        return cachedSquareSprite;
    }
}
#endif
