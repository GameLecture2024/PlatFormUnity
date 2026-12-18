using UnityEngine;

public class Bottom : MonoBehaviour
{
    [Header("차체 서스펜션 설정")]
    public float suspensionFrequency = 14f;
    public float suspensionAmplitude = 0.025f;
    public float pitchAngle = 3.5f;

    private Vector3 initialLocalPos;
    private float timer = 0f;

    private void Awake()
    {
        initialLocalPos = transform.localPosition;
    }

    public void Animate(float velocityX, float accelerationDelta)
    {
        float speedRatio = Mathf.Abs(velocityX);

        // 바퀴 구름에 맞춘 서스펜션 반동
        timer += Time.deltaTime * (speedRatio > 0.05f ? suspensionFrequency : 4f);
        float yOffset = Mathf.Cos(timer) * (speedRatio > 0.05f ? suspensionAmplitude : suspensionAmplitude * 0.25f);
        transform.localPosition = initialLocalPos + new Vector3(0f, yOffset, 0f);

        // 출발 시 뒤로 젖혀지고 브레이크 시 앞으로 쏠리는 피치(Pitch) 효과
        float targetZRotation = Mathf.Clamp(-accelerationDelta * 0.8f, -pitchAngle, pitchAngle);
        Quaternion targetRot = Quaternion.Euler(0f, 0f, targetZRotation);
        transform.localRotation = Quaternion.Lerp(transform.localRotation, targetRot, Time.deltaTime * 12f);
    }
}
