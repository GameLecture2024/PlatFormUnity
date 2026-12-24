using UnityEngine;

public class AirlinerAirplaneController : AirplaneBaseController
{
    [Header("여객기 엔진 스풀업 관성 특성")]
    public float spoolUpRate = 1.2f;
    public float spoolDownRate = 0.8f;

    private float currentThrottlePower = 0f;

    protected override void UpdateSpeed(float fdt)
    {
        float targetPower = isThrottlingInput ? 1f : 0f;
        float rate = isThrottlingInput ? spoolUpRate : spoolDownRate;
        currentThrottlePower = Mathf.MoveTowards(currentThrottlePower, targetPower, rate * fdt);

        if (currentThrottlePower > 0.01f)
        {
            currentSpeed += airplaneData.acceleration * currentThrottlePower * fdt;
        }
        else
        {
            float decel = isGrounded ? airplaneData.dragOnGround : airplaneData.dragOnGround * 0.3f;
            currentSpeed -= decel * fdt;
        }

        currentSpeed = Mathf.Clamp(currentSpeed, 0f, airplaneData.maxSpeed);
    }
}
