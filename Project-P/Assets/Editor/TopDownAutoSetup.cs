using UnityEngine;
using UnityEditor;

public class TopDownAutoSetup : EditorWindow
{
    [MenuItem("Tools/Setup TopDown 2D Player & Camera")]
    public static void SetupScene()
    {
        // 1. 씬에서 Player 태그를 가진 오브젝트 찾기 (없으면 새로 생성)
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(player, "Create Player");
        }

        // 2. 플레이어 필수 컴포넌트 자동 부착 (중복 방지)
        if (player.GetComponent<SpriteRenderer>() == null)
        {
            var sr = Undo.AddComponent<SpriteRenderer>(player);
            // 기본 사각형 스프라이트 임시 할당 (유니티 내장 리소스)
            sr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        }

        if (player.GetComponent<BoxCollider2D>() == null)
        {
            Undo.AddComponent<BoxCollider2D>(player);
        }

        if (player.GetComponent<PlayerMovement>() == null)
        {
            // PlayerMovement에 [RequireComponent(typeof(Rigidbody2D))]가 있으므로 Rigidbody2D도 자동 추가됨
            Undo.AddComponent<PlayerMovement>(player);
        }

        // 3. 메인 카메라 설정
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            mainCam = camObj.AddComponent<Camera>();
            Undo.RegisterCreatedObjectUndo(camObj, "Create Main Camera");
        }

        mainCam.orthographic = true; // 2D 탑뷰 직교 투영 설정
        mainCam.transform.position = new Vector3(0f, 0f, -10f);

        if (mainCam.GetComponent<CameraFollow>() == null)
        {
            Undo.AddComponent<CameraFollow>(mainCam.gameObject);
        }

        // 4. 작업 완료 후 하이어라키에서 플레이어 선택 및 알림
        Selection.activeGameObject = player;
        Debug.Log("2D 탑뷰 플레이어 및 카메라 자동 세팅이 완료되었습니다!");
    }
}
