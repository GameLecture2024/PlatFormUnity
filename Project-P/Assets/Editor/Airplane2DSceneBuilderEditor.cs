using UnityEngine;
using UnityEditor;
using System.IO;

public class Airplane2DSceneBuilderEditor : EditorWindow
{
    [MenuItem("Tools/Airplane 2D Sim/Build Runway Scene & Prefab")]
    public static void BuildSceneAndPrefab()
    {
        // 1. 필수 태그(Runway) 자동 등록
        AddTagIfNotExists("Runway");

        // 2. 기본 2D Square 스프라이트 생성
        Sprite squareSprite = CreateSquareSprite();

        // 3. AirplaneDataSO 에셋 생성 및 로드 (Assets/Data/DefaultAirplaneData.asset)
        if (!AssetDatabase.IsValidFolder("Assets/Data"))
        {
            AssetDatabase.CreateFolder("Assets", "Data");
        }
        string dataAssetPath = "Assets/Data/DefaultAirplaneData.asset";
        AirplaneDataSO airplaneData = AssetDatabase.LoadAssetAtPath<AirplaneDataSO>(dataAssetPath);
        if (airplaneData == null)
        {
            airplaneData = ScriptableObject.CreateInstance<AirplaneDataSO>();
            airplaneData.maxSpeed = 28f;
            airplaneData.acceleration = 10f;
            airplaneData.dragOnGround = 3.5f;
            airplaneData.takeoffSpeed = 14f;
            airplaneData.pitchSpeed = 85f;
            airplaneData.liftForce = 0.72f;
            airplaneData.gravityScaleValue = 1.2f;
            AssetDatabase.CreateAsset(airplaneData, dataAssetPath);
        }

        // 4. 기존 동일 이름 오브젝트 정리
        GameObject oldRunway = GameObject.Find("Runway");
        if (oldRunway != null) Undo.DestroyObjectImmediate(oldRunway);

        GameObject oldAirplane = GameObject.Find("Airplane");
        if (oldAirplane != null) Undo.DestroyObjectImmediate(oldAirplane);

        // 5. 활주로(Runway) 오브젝트 생성 및 설정
        GameObject runway = new GameObject("Runway");
        Undo.RegisterCreatedObjectUndo(runway, "Create Runway");
        runway.tag = "Runway";
        runway.transform.position = new Vector3(150f, -2f, 0f);
        runway.transform.rotation = Quaternion.identity;
        runway.transform.localScale = new Vector3(350f, 1f, 1f);

        SpriteRenderer runwaySR = runway.AddComponent<SpriteRenderer>();
        runwaySR.sprite = squareSprite;
        runwaySR.color = new Color32(58, 58, 58, 255);

        BoxCollider2D runwayCol = runway.AddComponent<BoxCollider2D>();
        runwayCol.isTrigger = false;

        // 6. 비행기(Airplane) 오브젝트 생성 및 데이터 에셋 연결
        GameObject airplane = new GameObject("Airplane");
        Undo.RegisterCreatedObjectUndo(airplane, "Create Airplane");
        airplane.transform.position = new Vector3(0f, -0.8f, 0f);
        airplane.transform.rotation = Quaternion.identity;
        airplane.transform.localScale = new Vector3(2.2f, 0.7f, 1f);

        SpriteRenderer airplaneSR = airplane.AddComponent<SpriteRenderer>();
        airplaneSR.sprite = squareSprite;
        airplaneSR.color = new Color32(100, 195, 255, 255);
        airplaneSR.sortingOrder = 1;

        Rigidbody2D rb = airplane.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = airplaneData.gravityScaleValue;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D airplaneCol = airplane.AddComponent<BoxCollider2D>();
        airplaneCol.size = Vector2.one;
        airplaneCol.isTrigger = false;

        Airplane2DController controller = airplane.AddComponent<Airplane2DController>();
        controller.airplaneData = airplaneData;

        // 7. 비행기 프리팹(Assets/Prefabs/Airplane.prefab) 저장 및 씬 인스턴스 연결
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }
        string prefabPath = "Assets/Prefabs/Airplane.prefab";
        GameObject airplanePrefabInstance = PrefabUtility.SaveAsPrefabAssetAndConnect(
            airplane,
            prefabPath,
            InteractionMode.UserAction
        );

        // 8. Main Camera 설정 및 SideViewCameraFollow 연결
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
        mainCam.transform.rotation = Quaternion.identity;

        SideViewCameraFollow camFollow = mainCam.GetComponent<SideViewCameraFollow>();
        if (camFollow == null)
        {
            camFollow = mainCam.gameObject.AddComponent<SideViewCameraFollow>();
        }
        camFollow.target = airplanePrefabInstance.transform;
        camFollow.offset = new Vector3(4f, 1.5f, -10f);
        camFollow.smoothSpeed = 6f;

        Selection.activeGameObject = airplanePrefabInstance;
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Airplane 2D Sim] DefaultAirplaneData.asset, 활주로, 비행기 프리팹 및 카메라 세팅이 완료되었습니다.");
    }

    private static void AddTagIfNotExists(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");

        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            SerializedProperty t = tagsProp.GetArrayElementAtIndex(i);
            if (t.stringValue.Equals(tagName)) return;
        }

        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        SerializedProperty newTag = tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1);
        newTag.stringValue = tagName;
        tagManager.ApplyModifiedProperties();
    }

    private static Sprite CreateSquareSprite()
    {
        string folderPath = "Assets/GeneratedSprites";
        string assetPath = folderPath + "/WhiteSquare.png";

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder("Assets", "GeneratedSprites");
        }

        if (!File.Exists(assetPath))
        {
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color[] colors = new Color[16 * 16];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            tex.SetPixels(colors);
            tex.Apply();

            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }
}
