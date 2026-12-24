using UnityEngine;

public class FighterAirplaneController : AirplaneBaseController
{
    [Header("전투기 애프터버너 특성")]
    public float afterburnerDelay = 1.2f;
    public float afterburnerAccelMultiplier = 1.65f;
    public float afterburnerSpeedMultiplier = 1.3f;

    private float throttleHoldTimer = 0f;
    private bool isAfterburnerActive = false;

    protected override void UpdateSpeed(float fdt)
    {
        if (isThrottlingInput)
        {
            throttleHoldTimer += fdt;
            isAfterburnerActive = throttleHoldTimer >= afterburnerDelay;

            float accel = isAfterburnerActive
                ? airplaneData.acceleration * afterburnerAccelMultiplier
                : airplaneData.acceleration;

            currentSpeed += accel * fdt;
        }
        else
        {
            throttleHoldTimer = 0f;
            isAfterburnerActive = false;

            float decel = isGrounded ? airplaneData.dragOnGround : airplaneData.dragOnGround * 0.35f;
            currentSpeed -= decel * fdt;
        }

        float topSpeed = isAfterburnerActive
            ? airplaneData.maxSpeed * afterburnerSpeedMultiplier
            : airplaneData.maxSpeed;

        currentSpeed = Mathf.MoveTowards(currentSpeed, Mathf.Clamp(currentSpeed, 0f, topSpeed), 25f * fdt);
    }

    protected override void UpdatePitch(float fdt)
    {
        float input = pitchInput;

        if (!isGrounded || isAirborne)
        {
            if (isGrounded && input < 0f)
                input = 0f;

            currentAngle += input * airplaneData.pitchSpeed * fdt;
            currentAngle = Mathf.Clamp(currentAngle, -65f, 65f);
        }
        else
        {
            currentAngle = Mathf.MoveTowards(currentAngle, 0f, airplaneData.pitchSpeed * fdt);
        }

        rb.MoveRotation(currentAngle);
    }
}
