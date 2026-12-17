using UnityEngine;

public class CoinActor : MonoBehaviour
{
    [Header("회전 설정")]
    public float rotateSpeed = 120f; // 초당 회전 각도

    [Header("크기 애니메이션 설정")]
    public float pulseSpeed = 4f;    // 크기 변화 속도
    public float pulseAmount = 0.2f; // 크기 변화 폭 (0.2 = ±20%)

    private Vector3 initialScale;

    void Start()
    {
        initialScale = transform.localScale;
    }

    void Update()
    {
        // 1. 혼자서 회전 (Y축 기준 3D 회전 느낌 또는 Z축 2D 회전)
        transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f);

        // 2. 크기가 작아졌다 커졌다 반복 (Sin 파형 활용)
        float scaleFactor = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        transform.localScale = initialScale * scaleFactor;
    }
}
