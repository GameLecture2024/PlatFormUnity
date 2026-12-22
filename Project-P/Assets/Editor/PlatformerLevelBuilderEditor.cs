using System;
using UnityEditor;
using UnityEngine;

public class PlatformerLevelBuilderEditor : EditorWindow
{
    // 1. Player Settings
    private Vector2 playerPosition = new Vector2(-5f, 1f);
    private Vector2 playerScale = new Vector2(1f, 1f);
    private float gravityScale = 2.5f;
    private float moveSpeed = 6f;
    private float jumpForce = 12f;
    private Color playerColor = new Color(0.2f, 0.7f, 1f, 1f);

    // 2. Base Floor (Starting Ground) Settings
    private bool createBaseFloor = true;
    private Vector2 baseFloorPosition = new Vector2(-4f, -0.5f);
    private Vector2 baseFloorScale = new Vector2(6f, 0.6f);

    // 3. Step Platforms Settings
    private int platformCount = 5;
    private Vector2 firstPlatformPosition = new Vector2(0.5f, 1.2f);
    private Vector2 platformStepOffset = new Vector2(2.8f, 1.5f);
    private Vector2 platformScale = new Vector2(2.4f, 0.4f);
    private Color groundColor = new Color(0.35f, 0.38f, 0.42f, 1f);

    // 4. Goal Flag Settings
    private bool autoPlaceGoalOnLastPlatform = true;
    private Vector2 customGoalPosition = new Vector2(12f, 8f);
    private Vector2 goalScale = new Vector2(0.6f, 1.4f);
    private Color goalColor = new Color(1f, 0.85f, 0.1f, 1f);

    private Vector2 scrollPos;

    [MenuItem("Tools/2D Platformer Level Builder")]
    public static void ShowWindow()
    {
        PlatformerLevelBuilderEditor window = GetWindow<PlatformerLevelBuilderEditor>("2D Level Builder");
        window.minSize = new Vector2(360, 520);
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.LabelField("Unity 6 2D 플랫포머 레벨 생성기", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("설명서의 태그, Rigidbody 2D, Collider 2D 및 스크립트를 지정한 수치대로 씬에 자동 생성합니다.", MessageType.Info);
        EditorGUILayout.Space(8);

        // --- Player Section ---
        EditorGUILayout.LabelField("1. Player 설정", EditorStyles.boldLabel);
        playerPosition = EditorGUILayout.Vector2Field("시작 위치 (Position)", playerPosition);
        playerScale = EditorGUILayout.Vector2Field("크기 (Scale)", playerScale);
        gravityScale = EditorGUILayout.FloatField("Gravity Scale", gravityScale);
        moveSpeed = EditorGUILayout.FloatField("Move Speed", moveSpeed);
        jumpForce = EditorGUILayout.FloatField("Jump Force", jumpForce);
        playerColor = EditorGUILayout.ColorField("색상 (Color)", playerColor);
        EditorGUILayout.Space(10);

        // --- Base Floor Section ---
        EditorGUILayout.LabelField("2. 시작 바닥 (Base Ground) 설정", EditorStyles.boldLabel);
        createBaseFloor = EditorGUILayout.Toggle("시작 바닥 생성", createBaseFloor);
        using (new EditorGUI.DisabledScope(!createBaseFloor))
        {
            baseFloorPosition = EditorGUILayout.Vector2Field("바닥 위치 (Position)", baseFloorPosition);
            baseFloorScale = EditorGUILayout.Vector2Field("바닥 크기 (Scale)", baseFloorScale);
        }
        EditorGUILayout.Space(10);

        // --- Platforms Section ---
        EditorGUILayout.LabelField("3. 계단 발판 (Ground) 설정", EditorStyles.boldLabel);
        platformCount = Mathf.Max(0, EditorGUILayout.IntField("발판 개수 (Count)", platformCount));
        firstPlatformPosition = EditorGUILayout.Vector2Field("첫 번째 발판 위치", firstPlatformPosition);
        platformStepOffset = EditorGUILayout.Vector2Field("발판 간격 (X, Y 오프셋)", platformStepOffset);
        platformScale = EditorGUILayout.Vector2Field("발판 크기 (Scale)", platformScale);
        groundColor = EditorGUILayout.ColorField("발판 색상 (Color)", groundColor);
        EditorGUILayout.Space(10);

        // --- Goal Section ---
        EditorGUILayout.LabelField("4. 깃발 (Goal) 설정", EditorStyles.boldLabel);
        autoPlaceGoalOnLastPlatform = EditorGUILayout.Toggle("마지막 발판 위에 자동 배치", autoPlaceGoalOnLastPlatform);
        using (new EditorGUI.DisabledScope(autoPlaceGoalOnLastPlatform))
        {
            customGoalPosition = EditorGUILayout.Vector2Field("직접 위치 지정", customGoalPosition);
        }
        goalScale = EditorGUILayout.Vector2Field("깃발 크기 (Scale)", goalScale);
        goalColor = EditorGUILayout.ColorField("깃발 색상 (Color)", goalColor);
        EditorGUILayout.Space(15);

        // --- Build Button ---
        GUI.backgroundColor = new Color(0.3f, 0.85f, 0.5f);
        if (GUILayout.Button("레벨 오브젝트 일괄 생성", GUILayout.Height(38)))
        {
            BuildLevel();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(5);
        if (GUILayout.Button("생성된 Level_Root 삭제", GUILayout.Height(24)))
        {
            ClearExistingLevel();
        }

        EditorGUILayout.EndScrollView();
    }

    private void BuildLevel()
    {
        EnsureTagExists("Player");
        EnsureTagExists("Ground");

        ClearExistingLevel();

        GameObject root = new GameObject("Level_Root");
        Undo.RegisterCreatedObjectUndo(root, "Create 2D Platformer Level");

        Sprite squareSprite = GetBuiltInSquareSprite();

        // 1. Create Player
        GameObject player = CreateSquareObject("Player", playerPosition, playerScale, playerColor, squareSprite, root.transform);
        player.tag = "Player";

        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravityScale;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        BoxCollider2D playerCol = player.AddComponent<BoxCollider2D>();
        playerCol.isTrigger = false;

        Type playerCtrlType = FindScriptType("PlayerController2D");
        if (playerCtrlType != null)
        {
            Component ctrl = player.AddComponent(playerCtrlType);
            SerializedObject so = new SerializedObject(ctrl);
            SerializedProperty speedProp = so.FindProperty("moveSpeed");
            SerializedProperty jumpProp = so.FindProperty("jumpForce");
            if (speedProp != null) speedProp.floatValue = moveSpeed;
            if (jumpProp != null) jumpProp.floatValue = jumpForce;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogWarning("[Level Builder] PlayerController2D.cs 스크립트를 찾을 수 없어 컴포넌트 부착을 건너뛰었습니다.");
        }

        // 2. Create Base Floor
        Vector2 lastSurfacePos = baseFloorPosition;
        Vector2 lastSurfaceScale = baseFloorScale;

        if (createBaseFloor)
        {
            GameObject baseFloor = CreateSquareObject("Ground_Base", baseFloorPosition, baseFloorScale, groundColor, squareSprite, root.transform);
            baseFloor.tag = "Ground";
            BoxCollider2D baseCol = baseFloor.AddComponent<BoxCollider2D>();
            baseCol.isTrigger = false;
        }

        // 3. Create Step Platforms
        for (int i = 0; i < platformCount; i++)
        {
            Vector2 pos = firstPlatformPosition + platformStepOffset * i;
            GameObject platform = CreateSquareObject($"Ground_{i + 1:00}", pos, platformScale, groundColor, squareSprite, root.transform);
            platform.tag = "Ground";

            BoxCollider2D col = platform.AddComponent<BoxCollider2D>();
            col.isTrigger = false;

            lastSurfacePos = pos;
            lastSurfaceScale = platformScale;
        }

        // 4. Create Goal Flag
        Vector2 finalGoalPos = customGoalPosition;
        if (autoPlaceGoalOnLastPlatform && (createBaseFloor || platformCount > 0))
        {
            float topY = lastSurfacePos.y + (lastSurfaceScale.y * 0.5f) + (goalScale.y * 0.5f);
            finalGoalPos = new Vector2(lastSurfacePos.x, topY);
        }

        GameObject goal = CreateSquareObject("Goal", finalGoalPos, goalScale, goalColor, squareSprite, root.transform);
        BoxCollider2D goalCol = goal.AddComponent<BoxCollider2D>();
        goalCol.isTrigger = true;

        Type goalFlagType = FindScriptType("GoalFlag");
        if (goalFlagType != null)
        {
            goal.AddComponent(goalFlagType);
        }
        else
        {
            Debug.LogWarning("[Level Builder] GoalFlag.cs 스크립트를 찾을 수 없어 컴포넌트 부착을 건너뛰었습니다.");
        }

        Selection.activeGameObject = root;
        Debug.Log("[Level Builder] 2D 플랫포머 레벨 생성이 완료되었습니다!");
    }

    private GameObject CreateSquareObject(string objName, Vector2 pos, Vector2 scale, Color color, Sprite sprite, Transform parent)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;

        return go;
    }

    private Sprite GetBuiltInSquareSprite()
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    private void EnsureTagExists(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName)
                return;
        }

        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }

    private Type FindScriptType(string typeName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(typeName);
            if (type != null) return type;
        }
        return null;
    }

    private void ClearExistingLevel()
    {
        GameObject existing = GameObject.Find("Level_Root");
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }
    }
}
