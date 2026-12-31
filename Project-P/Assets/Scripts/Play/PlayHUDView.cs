using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CloudPostOffice.Play
{
    public class PlayHUDView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI streakText;
        [SerializeField] private Image timerFillImage;
        [SerializeField] private Button pauseButton;

        [Header("Timer Bar Colors")]
        [SerializeField] private Color normalBarColor = new Color(0.969f, 0.776f, 0.267f, 1f);
        [SerializeField] private Color warningBarColor = new Color(0.910f, 0.353f, 0.353f, 1f);
        [SerializeField, Range(0.05f, 0.5f)] private float warningThreshold = 0.25f;

        public void BindPauseButton(UnityAction onPauseClicked)
        {
            if (pauseButton == null) return;
            pauseButton.onClick.RemoveAllListeners();
            pauseButton.onClick.AddListener(onPauseClicked);
        }

        public void UpdateScore(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = score.ToString("N0");
            }
        }

        public void UpdateStreak(int streak)
        {
            if (streakText == null) return;

            if (streak > 0)
            {
                streakText.gameObject.SetActive(true);
                streakText.text = $"연속 {streak}통";
            }
            else
            {
                streakText.gameObject.SetActive(false);
            }
        }

        public void UpdateTimer(float remainingTime, float maxTime)
        {
            if (timerFillImage == null) return;

            float ratio = maxTime > 0f ? Mathf.Clamp01(remainingTime / maxTime) : 0f;
            timerFillImage.fillAmount = ratio;
            timerFillImage.color = ratio <= warningThreshold ? warningBarColor : normalBarColor;
        }
    }
}
