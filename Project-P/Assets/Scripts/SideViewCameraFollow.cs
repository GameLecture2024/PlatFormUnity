using UnityEngine;

public class SideViewCameraFollow : MonoBehaviour
{
    public Transform target;       // 추적할 비행기 Transform
    public Vector3 offset;         // 카메라 오프셋
    public float smoothSpeed;      // 추적 부드러움 정도

    void Start()
    {
        offset = new Vector3(4f, 1.5f, -10f); // 비행기가 화면 좌측 하단 쪽에 보이도록 설정
        smoothSpeed = 6f;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        // 활주로 아래로 카메라가 너무 내려가지 않도록 최소 높이 제한
        desiredPosition.y = Mathf.Max(desiredPosition.y, 1.5f);

        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}
