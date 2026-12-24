using UnityEngine;

public class GliderAirplaneController : AirplaneBaseController
{
    [Header("글라이더 활공 에너지 특성")]
    public float diveAcceleration = 11f;
    public float climbDrag = 5.5f;

    protected override void UpdateSpeed(float fdt)
    {
        if (isThrottlingInput)
        {
            currentSpeed += airplaneData.acceleration * fdt;
        }
        else
        {
            float decel = isGrounded ? airplaneData.dragOnGround : airplaneData.dragOnGround * 0.15f;
            currentSpeed -= decel * fdt;
        }

        if (isAirborne && !isGrounded)
        {
            float sinAngle = Mathf.Sin(currentAngle * Mathf.Deg2Rad);
            if (sinAngle < 0f)
            {
                currentSpeed += (-sinAngle) * diveAcceleration * fdt;
            }
            else
            {
                currentSpeed -= sinAngle * climbDrag * fdt;
            }
        }

        currentSpeed = Mathf.Clamp(currentSpeed, 0f, airplaneData.maxSpeed);
    }

    protected override void ApplyAerodynamics(float fdt)
    {
        float rad = currentAngle * Mathf.Deg2Rad;
        Vector2 forwardDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        Vector2 velocity = forwardDir * currentSpeed;

        if (isAirborne)
        {
            float liftRatio = Mathf.Clamp01(currentSpeed / airplaneData.takeoffSpeed);
            rb.gravityScale = Mathf.Lerp(airplaneData.gravityScaleValue, 0.06f, liftRatio);
            velocity.y += (currentSpeed * airplaneData.liftForce * Mathf.Sin(rad));
        }
        else
        {
            rb.gravityScale = airplaneData.gravityScaleValue;
            velocity.y = rb.linearVelocity.y;
        }

        rb.linearVelocity = velocity;
    }
}
