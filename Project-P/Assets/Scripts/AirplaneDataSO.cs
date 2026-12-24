using UnityEngine;

[CreateAssetMenu(fileName = "NewAirplaneData", menuName = "Airplane 2D Sim/Airplane Data")]
public class AirplaneDataSO : ScriptableObject
{
    [Header("기체 정보")]
    public string airplaneName = "기본 비행기";
    [TextArea] public string description = "균형 잡힌 표준 비행기";

    [Header("속도 및 추력 설정")]
    public float maxSpeed = 28f;
    public float acceleration = 10f;
    public float dragOnGround = 3.5f;
    public float takeoffSpeed = 14f;

    [Header("공중 제어 및 양력 설정")]
    public float pitchSpeed = 85f;
    public float liftForce = 0.72f;
    public float gravityScaleValue = 1.2f;
}
