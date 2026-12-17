using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("추적 대상")]
    public Transform target; // 플레이어 오브젝트 연결

    [Header("카메라 이동 설정")]
    public float smoothSpeed = 5f; // 카메라가 따라가는 부드러움 정도
    public Vector3 offset = new Vector3(0f, 0f, -10f); // 2D 카메라 기본 Z축 거리 유지

    void LateUpdate()
    {
        if (target == null) return;

        // 목표 위치 계산
        Vector3 desiredPosition = target.position + offset;
        
        // 부드럽게 보간(Lerp)하여 이동
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;
    }
}
