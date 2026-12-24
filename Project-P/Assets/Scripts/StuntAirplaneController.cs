using UnityEngine;

public class StuntAirplaneController : AirplaneBaseController
{
    protected override void UpdatePitch(float fdt)
    {
        float input = pitchInput;

        if (!isGrounded || isAirborne)
        {
            if (isGrounded && input < 0f)
                input = 0f;

            currentAngle += input * airplaneData.pitchSpeed * fdt;
            currentAngle = Mathf.Repeat(currentAngle + 180f, 360f) - 180f;
        }
        else
        {
            currentAngle = Mathf.MoveTowards(currentAngle, 0f, airplaneData.pitchSpeed * fdt);
        }

        rb.MoveRotation(currentAngle);
    }
}
