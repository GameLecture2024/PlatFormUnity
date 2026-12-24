using UnityEngine;

public class TrainerAirplaneController : AirplaneBaseController
{
    [Header("훈련기 자동 수평 복원 특성")]
    public float autoLevelSpeed = 45f;

    protected override void UpdatePitch(float fdt)
    {
        float input = pitchInput;

        if (!isGrounded || isAirborne)
        {
            if (isGrounded && input < 0f)
                input = 0f;

            if (Mathf.Approximately(input, 0f))
            {
                currentAngle = Mathf.MoveTowards(currentAngle, 0f, autoLevelSpeed * fdt);
            }
            else
            {
                currentAngle += input * airplaneData.pitchSpeed * fdt;
                currentAngle = Mathf.Clamp(currentAngle, -35f, 35f);
            }
        }
        else
        {
            currentAngle = Mathf.MoveTowards(currentAngle, 0f, airplaneData.pitchSpeed * fdt);
        }

        rb.MoveRotation(currentAngle);
    }
}
