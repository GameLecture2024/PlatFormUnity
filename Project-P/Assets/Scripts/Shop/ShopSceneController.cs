using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CloudPostOffice.Shop
{
    [Serializable]
    public class ShopItemUI
    {
        public string itemId;
        public string itemName;
        public int price;
        public Button buyButton;
        public Image buyButtonImage;
        public Text buyButtonText;
    }

    public class ShopSceneController : MonoBehaviour
    {
        [Header("Top & Bottom UI")]
        [SerializeField] private Text coinText;
        [SerializeField] private Button backButton;
        [SerializeField] private Button startGameButton;

        [Header("Shop Items (4종)")]
        [SerializeField] private ShopItemUI[] shopItems;

        [Header("Scene Names")]
        [SerializeField] private string titleSceneName = "Title";
        [SerializeField] private string playSceneName = "Play";

        private const string CoinKey = "CloudPostOffice_Coins";
        private const string ItemOwnedPrefix = "CloudPostOffice_Item_";

        private static readonly Color AffordableColor = new Color32(0xF9, 0xC7, 0x4F, 0xFF);
        private static readonly Color InsufficientColor = new Color32(0x8A, 0x94, 0xA6, 0xFF);
        private static readonly Color PurchasedColor = new Color32(0x4E, 0xBC, 0x8E, 0xFF);
        private static readonly Color DarkTextColor = new Color32(0x1E, 0x29, 0x4B, 0xFF);

        private void Start()
        {
            if (!PlayerPrefs.HasKey(CoinKey))
            {
                PlayerPrefs.SetInt(CoinKey, 260);
                PlayerPrefs.Save();
            }

            if (backButton != null)
                backButton.onClick.AddListener(() => LoadSceneSafe(titleSceneName));

            if (startGameButton != null)
                startGameButton.onClick.AddListener(() => LoadSceneSafe(playSceneName));

            if (shopItems != null)
            {
                for (int i = 0; i < shopItems.Length; i++)
                {
                    int index = i;
                    if (shopItems[index].buyButton != null)
                        shopItems[index].buyButton.onClick.AddListener(() => OnClickBuyItem(index));
                }
            }

            RefreshShopUI();
        }

        public void RefreshShopUI()
        {
            int currentCoins = PlayerPrefs.GetInt(CoinKey, 260);
            if (coinText != null)
                coinText.text = $"{currentCoins:N0}";

            if (shopItems == null) return;

            foreach (var item in shopItems)
            {
                if (item == null || item.buyButton == null) continue;

                bool isOwned = PlayerPrefs.GetInt(ItemOwnedPrefix + item.itemId, 0) == 1;

                if (isOwned)
                {
                    item.buyButton.interactable = false;
                    item.buyButtonImage.color = PurchasedColor;
                    item.buyButtonText.color = Color.white;
                    item.buyButtonText.fontSize = 40;
                    item.buyButtonText.text = "보유중";
                }
                else if (currentCoins >= item.price)
                {
                    item.buyButton.interactable = true;
                    item.buyButtonImage.color = AffordableColor;
                    item.buyButtonText.color = DarkTextColor;
                    item.buyButtonText.fontSize = 46;
                    item.buyButtonText.text = $"{item.price:N0}";
                }
                else
                {
                    item.buyButton.interactable = false;
                    item.buyButtonImage.color = InsufficientColor;
                    item.buyButtonText.color = Color.white;
                    item.buyButtonText.fontSize = 32;
                    item.buyButtonText.text = "동전 부족\n" + item.price.ToString("N0");
                }
            }
        }

        private void OnClickBuyItem(int index)
        {
            if (shopItems == null || index < 0 || index >= shopItems.Length) return;

            ShopItemUI item = shopItems[index];
            int currentCoins = PlayerPrefs.GetInt(CoinKey, 260);
            bool isOwned = PlayerPrefs.GetInt(ItemOwnedPrefix + item.itemId, 0) == 1;

            if (isOwned || currentCoins < item.price) return;

            currentCoins -= item.price;
            PlayerPrefs.SetInt(CoinKey, currentCoins);
            PlayerPrefs.SetInt(ItemOwnedPrefix + item.itemId, 1);
            PlayerPrefs.Save();

            Debug.Log($"[Shop] '{item.itemName}' 구매 완료! 남은 동전: {currentCoins}");
            RefreshShopUI();
        }

        private void LoadSceneSafe(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                SceneManager.LoadScene(sceneName);
            else
                Debug.Log($"[Shop] '{sceneName}' 씬이 Build Settings에 등록되지 않았습니다.");
        }
    }
}
