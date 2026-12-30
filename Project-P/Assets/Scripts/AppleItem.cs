using UnityEngine;
using UnityEngine.UI;

public class AppleItem : MonoBehaviour
{
    public int row;
    public int col;
    public int value;
    public bool isRemoved = false;

    [Header("References")]
    public Image appleImage;
    public Text numberText;
    public RectTransform rectTransform;

    private readonly Color normalColor = new Color(0.90f, 0.22f, 0.21f, 1f);
    private readonly Color selectedColor = new Color(1.0f, 0.72f, 0.15f, 1f);

    public void Init(int r, int c, int val)
    {
        row = r;
        col = c;
        value = val;
        isRemoved = false;
        gameObject.SetActive(true);

        if (numberText != null)
            numberText.text = val.ToString();

        SetHighlighted(false);
    }

    public void SetHighlighted(bool highlighted)
    {
        if (appleImage != null)
            appleImage.color = highlighted ? selectedColor : normalColor;
    }

    public void RemoveApple()
    {
        isRemoved = true;
        gameObject.SetActive(false);
    }
}
