using System.Collections.Generic;
using UnityEngine;

public class AppleBoard : MonoBehaviour
{
    [Header("Grid Settings")]
    public int rows = 10;
    public int cols = 17;

    [Header("References")]
    public RectTransform boardRect;
    public RectTransform appleContainer;

    private AppleItem[,] grid;
    private readonly List<AppleItem> currentSelected = new List<AppleItem>();

    public IReadOnlyList<AppleItem> CurrentSelected => currentSelected;

    public void CacheGridItems()
    {
        grid = new AppleItem[rows, cols];
        if (appleContainer == null) return;

        AppleItem[] items = appleContainer.GetComponentsInChildren<AppleItem>(true);
        foreach (var item in items)
        {
            if (item.row >= 0 && item.row < rows && item.col >= 0 && item.col < cols)
            {
                grid[item.row, item.col] = item;
            }
        }
    }

    public void ResetBoard()
    {
        if (grid == null) CacheGridItems();
        ClearSelection();

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (grid[r, c] != null)
                {
                    int randomVal = Random.Range(1, 10);
                    grid[r, c].Init(r, c, randomVal);
                }
            }
        }
    }

    public int UpdateSelection(Rect localSelectionRect)
    {
        ClearSelection();

        int sum = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                AppleItem item = grid[r, c];
                if (item == null || item.isRemoved) continue;

                Vector2 itemCenter = item.rectTransform.anchoredPosition;
                if (localSelectionRect.Contains(itemCenter))
                {
                    item.SetHighlighted(true);
                    currentSelected.Add(item);
                    sum += item.value;
                }
            }
        }
        return sum;
    }

    public int TryCollectSelected()
    {
        int sum = 0;
        foreach (var item in currentSelected)
            sum += item.value;

        int collectedCount = 0;
        if (sum == 10 && currentSelected.Count > 0)
        {
            collectedCount = currentSelected.Count;
            foreach (var item in currentSelected)
                item.RemoveApple();
        }
        else
        {
            foreach (var item in currentSelected)
                item.SetHighlighted(false);
        }

        currentSelected.Clear();
        return collectedCount;
    }

    public void ClearSelection()
    {
        foreach (var item in currentSelected)
        {
            if (item != null)
                item.SetHighlighted(false);
        }
        currentSelected.Clear();
    }
}
