using UnityEngine;
using UnityEngine.SceneManagement;

namespace CloudPostOffice.Core
{
    public class GameDataManager : MonoBehaviour
    {
        public static GameDataManager Instance { get; private set; }

        [Header("Persistent Currency & Records")]
        [SerializeField] private int coins = 260;
        [SerializeField] private int bestScore = 0;

        [Header("Shop Buffs (Consumed on Play)")]
        [SerializeField] private bool hasHourglass;
        [SerializeField] private bool hasMagnifier;
        [SerializeField] private bool hasDoubleStamp;
        [SerializeField] private bool hasWingShield;

        [Header("Last Play Session Result")]
        [SerializeField] private int lastScore;
        [SerializeField] private int lastMaxStreak;
        [SerializeField] private int lastSortedCount;
        [SerializeField] private int lastEarnedCoins;

        public int Coins => coins;
        public int BestScore => bestScore;

        public bool HasHourglass => hasHourglass;
        public bool HasMagnifier => hasMagnifier;
        public bool HasDoubleStamp => hasDoubleStamp;
        public bool HasWingShield => hasWingShield;

        public int LastScore => lastScore;
        public int LastMaxStreak => lastMaxStreak;
        public int LastSortedCount => lastSortedCount;
        public int LastEarnedCoins => lastEarnedCoins;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadPersistentData();
        }

        private void LoadPersistentData()
        {
            coins = PlayerPrefs.GetInt("Coins", 260);
            bestScore = PlayerPrefs.GetInt("BestScore", 0);
        }

        public void SavePersistentData()
        {
            PlayerPrefs.SetInt("Coins", coins);
            PlayerPrefs.SetInt("BestScore", bestScore);
            PlayerPrefs.Save();
        }

        public bool TryPurchaseItem(string itemKey, int price)
        {
            if (coins < price) return false;

            switch (itemKey)
            {
                case "Hourglass":
                    if (hasHourglass) return false;
                    hasHourglass = true;
                    break;
                case "Magnifier":
                    if (hasMagnifier) return false;
                    hasMagnifier = true;
                    break;
                case "Stamp":
                    if (hasDoubleStamp) return false;
                    hasDoubleStamp = true;
                    break;
                case "Wing":
                    if (hasWingShield) return false;
                    hasWingShield = true;
                    break;
                default:
                    return false;
            }

            coins -= price;
            SavePersistentData();
            return true;
        }

        public void ConsumeAllBuffs(out bool hourglass, out bool magnifier, out bool doubleStamp, out bool wingShield)
        {
            hourglass = hasHourglass;
            magnifier = hasMagnifier;
            doubleStamp = hasDoubleStamp;
            wingShield = hasWingShield;

            hasHourglass = false;
            hasMagnifier = false;
            hasDoubleStamp = false;
            hasWingShield = false;
        }

        public void RecordGameResult(int score, int maxStreak, int sortedCount)
        {
            lastScore = score;
            lastMaxStreak = maxStreak;
            lastSortedCount = sortedCount;
            lastEarnedCoins = Mathf.Max(10, score / 10);

            if (score > bestScore)
            {
                bestScore = score;
            }

            coins += lastEarnedCoins;
            SavePersistentData();
        }

        public void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogWarning($"[GameDataManager] 씬 '{sceneName}'이 Build Settings에 등록되어 있지 않습니다.");
            }
        }
    }
}
