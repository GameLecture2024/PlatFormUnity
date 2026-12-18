using UnityEngine;

public class Window : MonoBehaviour
{
    [Header("창문 반짝임 및 흔들림 설정")]
    public float shimmerSpeed = 2.5f;
    public float minAlpha = 0.7f;
    public float maxAlpha = 1.0f;

    private SpriteRenderer spriteRenderer;
    private Vector3 initialLocalPos;
    private Color baseColor;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        initialLocalPos = transform.localPosition;
        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
        }
    }

    public void Animate(float velocityX, float accelerationDelta)
    {
        // 창문 빛 반사 효과 (투명도 미세 변화)
        if (spriteRenderer != null)
        {
            float shimmer = Mathf.PingPong(Time.time * shimmerSpeed, 1f);
            Color c = baseColor;
            c.a = Mathf.Lerp(minAlpha, maxAlpha, shimmer);
            spriteRenderer.color = c;
        }

        // 가속 방향의 반대로 아주 미세하게 관성 이동
        float xLag = Mathf.Clamp(-accelerationDelta * 0.004f, -0.02f, 0.02f);
        Vector3 targetPos = initialLocalPos + new Vector3(xLag, 0f, 0f);
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * 15f);
    }
}
