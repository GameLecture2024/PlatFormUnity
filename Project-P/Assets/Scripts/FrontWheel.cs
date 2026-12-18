using UnityEngine;

public class FrontWheel : MonoBehaviour
{
    [Header("앞바퀴 회전 및 서스펜션 설정")]
    public float wheelRadius = 0.5f;
    public float squashAmount = 0.05f;

    private Vector3 initialScale;

    private void Awake()
    {
        initialScale = transform.localScale;
    }

    public void RotateWheel(float velocityX)
    {
        // 이동 속도에 비례하여 바퀴 회전 (+X 이동 시 시계 방향 회전)
        float circumference = 2f * Mathf.PI * wheelRadius;
        float rotationAngle = -(velocityX / circumference) * 360f * Time.deltaTime;
        transform.Rotate(0f, 0f, rotationAngle);

        // 앞바퀴 미세 바운스/스쿼시 효과 (뒷바퀴와 약간의 위상차 부여)
        float speedFactor = Mathf.Clamp01(Mathf.Abs(velocityX) / 10f);
        float squash = Mathf.Cos(Time.time * 20f) * squashAmount * speedFactor;
        transform.localScale = new Vector3(
            initialScale.x + squash,
            initialScale.y - squash,
            initialScale.z
        );
    }
}
