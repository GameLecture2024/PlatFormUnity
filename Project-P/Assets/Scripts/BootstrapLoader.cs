using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CloudPostOffice.Core
{
    public class BootstrapLoader : MonoBehaviour
    {
        [Header("Bootstrap Settings")]
        [SerializeField] private string firstSceneName = "Title";
        [SerializeField] private float minimumSplashDelay = 0.25f;

        private IEnumerator Start()
        {
            if (GameDataManager.Instance == null)
            {
                GameObject managerObj = new GameObject("GameDataManager");
                managerObj.AddComponent<GameDataManager>();
            }

            yield return new WaitForSeconds(minimumSplashDelay);

            if (Application.CanStreamedLevelBeLoaded(firstSceneName))
            {
                SceneManager.LoadScene(firstSceneName);
            }
            else
            {
                Debug.LogError($"[BootstrapLoader] 시작 씬 '{firstSceneName}'을 찾을 수 없습니다. Build Settings를 확인하세요.");
            }
        }
    }
}
