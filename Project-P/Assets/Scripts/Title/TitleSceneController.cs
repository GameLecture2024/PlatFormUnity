using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CloudPostOffice.Title
{
    public class TitleSceneController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Text bestScoreText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button closeSettingsButton;

        [Header("Scene Names")]
        [SerializeField] private string playSceneName = "Play";
        [SerializeField] private string shopSceneName = "Shop";

        private const string BestScoreKey = "CloudPostOffice_BestScore";

        private void Start()
        {
            RefreshBestScore();

            if (startButton != null)
                startButton.onClick.AddListener(OnClickStartGame);

            if (shopButton != null)
                shopButton.onClick.AddListener(OnClickOpenShop);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(() => ToggleSettings(true));

            if (closeSettingsButton != null)
                closeSettingsButton.onClick.AddListener(() => ToggleSettings(false));

            if (settingsPanel != null)
                settingsPanel.SetActive(false);
        }

        public void RefreshBestScore()
        {
            int bestScore = PlayerPrefs.GetInt(BestScoreKey, 4120);
            if (bestScoreText != null)
            {
                bestScoreText.supportRichText = true;
                bestScoreText.text = $"최고 기록  <color=#F9C74F>{bestScore:N0}</color>";
            }
        }

        private void OnClickStartGame()
        {
            if (Application.CanStreamedLevelBeLoaded(playSceneName))
                SceneManager.LoadScene(playSceneName);
            else
                Debug.Log($"[Title] '{playSceneName}' 씬이 Build Settings에 등록되지 않았습니다.");
        }

        private void OnClickOpenShop()
        {
            if (Application.CanStreamedLevelBeLoaded(shopSceneName))
                SceneManager.LoadScene(shopSceneName);
            else
                Debug.Log($"[Title] '{shopSceneName}' 씬이 Build Settings에 등록되지 않았습니다.");
        }

        private void ToggleSettings(bool isOpen)
        {
            if (settingsPanel != null)
                settingsPanel.SetActive(isOpen);
        }
    }
}
