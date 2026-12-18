using UnityEngine;

public class Top : MonoBehaviour
{
    [Header("지붕 흔들림 설정")]
    public float bounceFrequency = 14f;
    public float bounceAmplitude = 0.03f;
    public float tiltAngle = 2.5f;

    private Vector3 initialLocalPos;
    private float timer = 0f;

    private void Awake()
    {
        initialLocalPos = transform.localPosition;
    }

    public void Animate(float velocityX, float accelerationDelta)
    {
        float speedRatio = Mathf.Abs(velocityX);

        // 주행 시 미세한 엔진/노면 진동 (상하 바운스)
        if (speedRatio > 0.05f)
        {
            timer += Time.deltaTime * bounceFrequency * (1f + speedRatio * 0.2f);
        }
        else
        {
            // 정차 시에도 미세한 공회전 진동
            timer += Time.deltaTime * 4f;
        }

        float yOffset = Mathf.Sin(timer) * (speedRatio > 0.05f ? bounceAmplitude : bounceAmplitude * 0.3f);
        transform.localPosition = initialLocalPos + new Vector3(0f, yOffset, 0f);

        // 가속/감속 관성에 따라 앞뒤로 살짝 기울어짐
        float targetZRotation = Mathf.Clamp(-accelerationDelta * 0.6f, -tiltAngle, tiltAngle);
        Quaternion targetRot = Quaternion.Euler(0f, 0f, targetZRotation);
        transform.localRotation = Quaternion.Lerp(transform.localRotation, targetRot, Time.deltaTime * 10f);
    }
}
