using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class AppleDragSelector : MonoBehaviour
{
    [Header("References")]
    public RectTransform boardRect;
    public RectTransform selectionBox;
    public Image selectionBoxImage;

    public event Action<Rect> OnDragUpdated;
    public event Action OnDragEnded;

    private bool isEnabled = false;
    private bool isDragging = false;
    private Vector2 dragStartLocalPos;

    private InputAction pointerPressAction;
    private InputAction pointerPositionAction;

    private void Awake()
    {
        pointerPressAction = new InputAction(
            name: "PointerPress",
            type: InputActionType.Button,
            binding: "<Pointer>/press"
        );

        pointerPositionAction = new InputAction(
            name: "PointerPosition",
            type: InputActionType.Value,
            binding: "<Pointer>/position"
        );

        pointerPressAction.started += HandleDragStarted;
        pointerPressAction.canceled += HandleDragCanceled;
    }

    private void OnEnable()
    {
        pointerPressAction.Enable();
        pointerPositionAction.Enable();
    }

    private void OnDisable()
    {
        pointerPressAction.Disable();
        pointerPositionAction.Disable();
    }

    private void OnDestroy()
    {
        pointerPressAction.started -= HandleDragStarted;
        pointerPressAction.canceled -= HandleDragCanceled;
        pointerPressAction.Dispose();
        pointerPositionAction.Dispose();
    }

    public void SetInputActive(bool active)
    {
        isEnabled = active;
        if (!active)
        {
            CancelDrag();
        }
    }

    public void CancelDrag()
    {
        isDragging = false;
        if (selectionBox != null)
            selectionBox.gameObject.SetActive(false);
    }

    public void SetSelectionValidColor(bool isValidTen)
    {
        if (selectionBoxImage == null) return;

        if (isValidTen)
            selectionBoxImage.color = new Color(0.30f, 0.85f, 0.35f, 0.35f);
        else
            selectionBoxImage.color = new Color(1.0f, 0.85f, 0.15f, 0.30f);
    }

    private void Update()
    {
        if (!isEnabled || !isDragging) return;

        Vector2 screenPos = pointerPositionAction.ReadValue<Vector2>();
        UpdateDragBox(screenPos);
    }

    private void HandleDragStarted(InputAction.CallbackContext ctx)
    {
        if (!isEnabled || boardRect == null) return;

        Vector2 screenPos = pointerPositionAction.ReadValue<Vector2>();
        if (!RectTransformUtility.RectangleContainsScreenPoint(boardRect, screenPos, null))
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, screenPos, null, out dragStartLocalPos))
        {
            isDragging = true;
            if (selectionBox != null)
            {
                selectionBox.gameObject.SetActive(true);
                selectionBox.anchoredPosition = dragStartLocalPos;
                selectionBox.sizeDelta = Vector2.zero;
            }
            UpdateDragBox(screenPos);
        }
    }

    private void UpdateDragBox(Vector2 screenPos)
    {
        if (boardRect == null || selectionBox == null) return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRect, screenPos, null, out Vector2 currentLocalPos))
            return;

        Vector2 min = Vector2.Min(dragStartLocalPos, currentLocalPos);
        Vector2 max = Vector2.Max(dragStartLocalPos, currentLocalPos);

        selectionBox.anchoredPosition = (min + max) * 0.5f;
        selectionBox.sizeDelta = max - min;

        Rect localRect = new Rect(min, max - min);
        OnDragUpdated?.Invoke(localRect);
    }

    private void HandleDragCanceled(InputAction.CallbackContext ctx)
    {
        if (!isDragging) return;

        CancelDrag();
        OnDragEnded?.Invoke();
    }
}
