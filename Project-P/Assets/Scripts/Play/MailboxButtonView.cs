using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CloudPostOffice.Play
{
    public class MailboxButtonView : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private StampShapeType shapeType;
        [SerializeField] private Button button;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image slotImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI labelText;

        public StampShapeType ShapeType => shapeType;

        public void Initialize(StampDefinition definition, Sprite iconSprite, Action<StampShapeType> onSelected)
        {
            shapeType = definition.shapeType;

            if (backgroundImage != null) backgroundImage.color = definition.themeColor;
            if (slotImage != null) slotImage.color = definition.slotColor;
            if (iconImage != null && iconSprite != null)
            {
                iconImage.sprite = iconSprite;
                iconImage.color = Color.white;
            }
            if (labelText != null) labelText.text = definition.displayName;

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() =>
                {
                    StartCoroutine(PunchScaleRoutine());
                    onSelected?.Invoke(shapeType);
                });
            }
        }

        private IEnumerator PunchScaleRoutine()
        {
            RectTransform rt = transform as RectTransform;
            if (rt == null) yield break;

            rt.localScale = new Vector3(0.94f, 0.94f, 1f);
            yield return new WaitForSeconds(0.08f);
            rt.localScale = Vector3.one;
        }
    }
}
