using UnityEngine;

public class BackWheel : MonoBehaviour
{
    [Header("뒷바퀴 회전 및 서스펜션 설정")]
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

        // 주행 속도에 따라 타이어가 지면에 눌리는 미세한 스쿼시 효과
        float speedFactor = Mathf.Clamp01(Mathf.Abs(velocityX) / 10f);
        float squash = Mathf.Sin(Time.time * 20f) * squashAmount * speedFactor;
        transform.localScale = new Vector3(
            initialScale.x + squash,
            initialScale.y - squash,
            initialScale.z
        );
    }
}
