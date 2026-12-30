using System;
using UnityEngine;
using UnityEngine.UI;

public class AppleGameHUD : MonoBehaviour
{
    [Header("HUD Elements")]
    public Text scoreText;
    public Slider timerSlider;
    public Button resetButton;

    [Header("Game Over Popup")]
    public GameObject gameOverPanel;
    public Text finalScoreText;
    public Button restartPopupButton;

    public event Action OnResetRequested;

    private void Awake()
    {
        if (resetButton != null)
            resetButton.onClick.AddListener(() => OnResetRequested?.Invoke());

        if (restartPopupButton != null)
            restartPopupButton.onClick.AddListener(() => OnResetRequested?.Invoke());
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null)
            scoreText.text = score.ToString();
    }

    public void InitTimer(float maxDuration)
    {
        if (timerSlider != null)
        {
            timerSlider.maxValue = maxDuration;
            timerSlider.value = maxDuration;
        }
    }

    public void UpdateTimer(float remainingTime)
    {
        if (timerSlider != null)
            timerSlider.value = Mathf.Max(0f, remainingTime);
    }

    public void HideGameOver()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
    }

    public void ShowGameOver(int finalScore)
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            if (finalScoreText != null)
                finalScoreText.text = $"최종 점수: {finalScore}점";
        }
    }
}
