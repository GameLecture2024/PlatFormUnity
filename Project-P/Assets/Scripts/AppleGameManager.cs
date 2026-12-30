using UnityEngine;

public class AppleGameManager : MonoBehaviour
{
    [Header("Game Rules")]
    public float gameDuration = 120f;

    [Header("Module References")]
    public AppleBoard board;
    public AppleDragSelector dragSelector;
    public AppleGameHUD hud;

    private int score = 0;
    private float remainingTime;
    private bool isPlaying = false;

    private void Awake()
    {
        if (dragSelector != null)
        {
            dragSelector.OnDragUpdated += HandleDragUpdated;
            dragSelector.OnDragEnded += HandleDragEnded;
        }

        if (hud != null)
        {
            hud.OnResetRequested += StartNewGame;
        }
    }

    private void OnDestroy()
    {
        if (dragSelector != null)
        {
            dragSelector.OnDragUpdated -= HandleDragUpdated;
            dragSelector.OnDragEnded -= HandleDragEnded;
        }

        if (hud != null)
        {
            hud.OnResetRequested -= StartNewGame;
        }
    }

    private void Start()
    {
        if (board != null)
            board.CacheGridItems();

        StartNewGame();
    }

    public void StartNewGame()
    {
        score = 0;
        remainingTime = gameDuration;
        isPlaying = true;

        if (board != null)
            board.ResetBoard();

        if (dragSelector != null)
            dragSelector.SetInputActive(true);

        if (hud != null)
        {
            hud.HideGameOver();
            hud.UpdateScore(score);
            hud.InitTimer(gameDuration);
        }
    }

    private void Update()
    {
        if (!isPlaying) return;

        remainingTime -= Time.deltaTime;
        if (hud != null)
            hud.UpdateTimer(remainingTime);

        if (remainingTime <= 0f)
        {
            EndGame();
        }
    }

    private void HandleDragUpdated(Rect localSelectionRect)
    {
        if (!isPlaying || board == null) return;

        int currentSum = board.UpdateSelection(localSelectionRect);
        if (dragSelector != null)
            dragSelector.SetSelectionValidColor(currentSum == 10);
    }

    private void HandleDragEnded()
    {
        if (!isPlaying || board == null) return;

        int collected = board.TryCollectSelected();
        if (collected > 0)
        {
            score += collected;
            if (hud != null)
                hud.UpdateScore(score);
        }
    }

    private void EndGame()
    {
        isPlaying = false;

        if (dragSelector != null)
            dragSelector.SetInputActive(false);

        if (board != null)
            board.ClearSelection();

        if (hud != null)
            hud.ShowGameOver(score);
    }
}
