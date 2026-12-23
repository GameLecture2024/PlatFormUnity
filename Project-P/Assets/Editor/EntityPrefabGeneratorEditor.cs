#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class EntityPrefabGeneratorEditor
{
    public const string EntityFolder = "Assets/Prefabs/Entity";

    [MenuItem("Tools/Hunting Game/1. Generate Missing Swim & Fly Entity Prefabs")]
    public static void GenerateMissingEntityPrefabs()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(EntityFolder);

        Sprite circleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        Sprite squareSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        string originalPath = EntityFolder + "/Herbivore_Original.prefab";
        GameObject originalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(originalPath);
        if (originalPrefab == null)
        {
            GameObject baseTemp = new GameObject("Herbivore_Original");
            var sr = baseTemp.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.color = Color.white;

            var rb = baseTemp.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            var col = baseTemp.AddComponent<CircleCollider2D>();
            col.radius = 0.45f;

            baseTemp.AddComponent<HerbivoreAI2D>();
            originalPrefab = PrefabUtility.SaveAsPrefabAsset(baseTemp, originalPath);
            Object.DestroyImmediate(baseTemp);
        }

        string bulletPath = EntityFolder + "/Bullet.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(bulletPath) == null)
        {
            GameObject bulletTemp = new GameObject("Bullet");
            var sr = bulletTemp.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.color = Color.yellow;
            bulletTemp.transform.localScale = new Vector3(0.25f, 0.25f, 1f);

            var rb = bulletTemp.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;

            var col = bulletTemp.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            bulletTemp.AddComponent<Bullet2D>();

            PrefabUtility.SaveAsPrefabAsset(bulletTemp, bulletPath);
            Object.DestroyImmediate(bulletTemp);
        }

        EnsureVariantPrefab(originalPrefab, "Herbivore_Rabbit", "토끼",
            circleSprite, new Color(0.95f, 0.95f, 0.95f), 0.65f,
            25f, 7.5f, 6.5f, 10f, 150,
            HerbivoreAI2D.MovementTrait.Land, false, 0f, 0f);

        EnsureVariantPrefab(originalPrefab, "Herbivore_Deer", "사슴",
            squareSprite, new Color(0.82f, 0.55f, 0.28f), 1.0f,
            50f, 6.0f, 5.5f, 9f, 200,
            HerbivoreAI2D.MovementTrait.Land, false, 0f, 0f);

        EnsureVariantPrefab(originalPrefab, "Herbivore_Elephant", "코끼리(반격형)",
            squareSprite, new Color(0.55f, 0.6f, 0.65f), 1.85f,
            150f, 3.2f, 4.5f, 8f, 400,
            HerbivoreAI2D.MovementTrait.Land, true, 1.8f, 20f);

        EnsureVariantPrefab(originalPrefab, "Herbivore_Swim_Hippo", "하마(수영/반격)",
            squareSprite, new Color(0.25f, 0.75f, 0.85f), 1.45f,
            110f, 4.2f, 5.0f, 8.5f, 300,
            HerbivoreAI2D.MovementTrait.Swim, true, 1.6f, 15f);

        EnsureVariantPrefab(originalPrefab, "Herbivore_Fly_Crane", "황새(비행)",
            circleSprite, new Color(0.9f, 0.85f, 0.35f), 0.85f,
            40f, 6.8f, 7.0f, 11f, 250,
            HerbivoreAI2D.MovementTrait.Fly, false, 0f, 0f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[" + EntityFolder + "] 폴더에 Swim, Fly 및 기본 엔티티 프리팹 준비가 완료되었습니다.");
    }

    private static void EnsureVariantPrefab(
        GameObject originalPrefab, string prefabName, string speciesName,
        Sprite sprite, Color color, float scale,
        float maxHealth, float moveSpeed, float detectRadius, float safeRadius, int scoreValue,
        HerbivoreAI2D.MovementTrait trait, bool canAttack, float attackRange, float attackDamage)
    {
        string path = EntityFolder + "/" + prefabName + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(originalPrefab);
        instance.transform.localScale = new Vector3(scale, scale, 1f);

        var sr = instance.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        if (trait == HerbivoreAI2D.MovementTrait.Fly)
        {
            sr.sortingOrder = 5;
        }

        var ai = instance.GetComponent<HerbivoreAI2D>();
        SerializedObject so = new SerializedObject(ai);
        so.FindProperty("speciesName").stringValue = speciesName;
        so.FindProperty("maxHealth").floatValue = maxHealth;
        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("detectRadius").floatValue = detectRadius;
        so.FindProperty("safeRadius").floatValue = safeRadius;
        so.FindProperty("scoreValue").intValue = scoreValue;
        so.FindProperty("movementTrait").enumValueIndex = (int)trait;
        so.FindProperty("canAttack").boolValue = canAttack;
        so.FindProperty("attackRange").floatValue = attackRange;
        so.FindProperty("attackDamage").floatValue = attackDamage;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(instance, path);
        Object.DestroyImmediate(instance);
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string normalized = path.Replace('\\', '/');
            int lastSlash = normalized.LastIndexOf('/');
            if (lastSlash > 0)
            {
                string parent = normalized.Substring(0, lastSlash);
                string folderName = normalized.Substring(lastSlash + 1);
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
#endif
