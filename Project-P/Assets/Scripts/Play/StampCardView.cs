using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CloudPostOffice.Play
{
    public class StampCardView : MonoBehaviour
    {
        [Header("Card Elements")]
        [SerializeField] private RectTransform cardRoot;
        [SerializeField] private RectTransform stampFrame;
        [SerializeField] private Image stampShapeImage;
        [SerializeField] private TextMeshProUGUI stampNameText;
        [SerializeField] private TextMeshProUGUI promptText;

        private Coroutine animCoroutine;

        public void SetStamp(StampDefinition definition, Sprite shapeSprite, bool useMagnifier)
        {
            if (stampShapeImage != null)
            {
                stampShapeImage.sprite = shapeSprite;
                stampShapeImage.color = definition.themeColor;
                float scale = useMagnifier ? 1.25f : 1.0f;
                stampShapeImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }

            if (stampNameText != null)
            {
                stampNameText.text = definition.displayName;
            }

            if (promptText != null)
            {
                promptText.text = "이 우표는 어느 우체통?";
            }

            PlayPopAnimation();
        }

        public void PlayWrongShake()
        {
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            animCoroutine = StartCoroutine(ShakeRoutine());
        }

        private void PlayPopAnimation()
        {
            if (cardRoot == null) return;
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            animCoroutine = StartCoroutine(PopRoutine());
        }

        private IEnumerator PopRoutine()
        {
            float duration = 0.12f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float s = Mathf.Lerp(0.92f, 1.0f, t);
                cardRoot.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            cardRoot.localScale = Vector3.one;
        }

        private IEnumerator ShakeRoutine()
        {
            if (cardRoot == null) yield break;
            Vector2 origin = cardRoot.anchoredPosition;
            float duration = 0.22f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float offset = Mathf.Sin(elapsed * 55f) * 18f * (1f - elapsed / duration);
                cardRoot.anchoredPosition = origin + new Vector2(offset, 0f);
                yield return null;
            }

            cardRoot.anchoredPosition = origin;
        }
    }
}
