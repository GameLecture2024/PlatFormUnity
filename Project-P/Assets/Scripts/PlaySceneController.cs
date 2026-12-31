using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CloudPostOffice.Play
{
    public class PlaySceneController : MonoBehaviour
    {
        [Header("Views")]
        [SerializeField] private PlayHUDView hudView;
        [SerializeField] private StampCardView stampCardView;
        [SerializeField] private List<MailboxButtonView> mailboxButtons = new List<MailboxButtonView>();

        [Header("Pause Overlay")]
        [SerializeField] private GameObject pauseOverlay;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button quitToTitleButton;

        [Header("Gameplay Settings")]
        [SerializeField] private float baseTimeLimit = 30f;
        [SerializeField] private int basePointsPerLetter = 100;
        [SerializeField] private int streakBonusPoints = 20;
        [SerializeField] private float wrongPenaltySeconds = 2.0f;
        [SerializeField] private string endingSceneName = "Ending";
        [SerializeField] private string titleSceneName = "Title";

        [Header("Shape Sprites")]
        [SerializeField] private Sprite circleSprite;
        [SerializeField] private Sprite squareSprite;
        [SerializeField] private Sprite triangleSprite;
        [SerializeField] private Sprite hexagonSprite;

        private readonly StampDefinition[] definitions = new StampDefinition[]
        {
            new StampDefinition
            {
                shapeType = StampShapeType.Circle,
                displayName = "동그라미",
                themeColor = new Color(0.949f, 0.518f, 0.471f, 1f),
                slotColor = new Color(0.851f, 0.408f, 0.361f, 1f)
            },
            new StampDefinition
            {
                shapeType = StampShapeType.Square,
                displayName = "네모",
                themeColor = new Color(0.392f, 0.773f, 0.639f, 1f),
                slotColor = new Color(0.286f, 0.651f, 0.522f, 1f)
            },
            new StampDefinition
            {
                shapeType = StampShapeType.Triangle,
                displayName = "세모",
                themeColor = new Color(0.969f, 0.710f, 0.263f, 1f),
                slotColor = new Color(0.851f, 0.588f, 0.169f, 1f)
            },
            new StampDefinition
            {
                shapeType = StampShapeType.Hexagon,
                displayName = "육각형",
                themeColor = new Color(0.616f, 0.522f, 0.910f, 1f),
                slotColor = new Color(0.490f, 0.396f, 0.800f, 1f)
            }
        };

        private StampShapeType currentTargetShape;
        private float maxTime;
        private float remainingTime;
        private int currentScore;
        private int currentStreak;
        private int maxStreak;
        private int sortedCount;
        private bool isPaused;
        private bool isGameOver;

        private bool hasHourglass;
        private bool hasMagnifier;
        private bool hasDoubleStamp;
        private bool hasWingShield;

        private void Start()
        {
            LoadShopBuffs();
            SetupSpritesIfMissing();
            SetupMailboxes();
            SetupPauseMenu();

            maxTime = baseTimeLimit + (hasHourglass ? 5f : 0f);
            remainingTime = maxTime;
            currentScore = 0;
            currentStreak = 0;
            maxStreak = 0;
            sortedCount = 0;
            isPaused = false;
            isGameOver = false;

            if (hudView != null)
            {
                hudView.BindPauseButton(TogglePause);
                hudView.UpdateScore(currentScore);
                hudView.UpdateStreak(currentStreak);
                hudView.UpdateTimer(remainingTime, maxTime);
            }

            SpawnNextLetter();
        }

        private void Update()
        {
            if (isPaused || isGameOver) return;

            remainingTime -= Time.deltaTime;
            if (hudView != null)
            {
                hudView.UpdateTimer(remainingTime, maxTime);
            }

            if (remainingTime <= 0f)
            {
                FinishGame();
            }
        }

        private void LoadShopBuffs()
        {
            hasHourglass = PlayerPrefs.GetInt("Item_Hourglass", 0) == 1;
            hasMagnifier = PlayerPrefs.GetInt("Item_Magnifier", 0) == 1;
            hasDoubleStamp = PlayerPrefs.GetInt("Item_Stamp", 0) == 1;
            hasWingShield = PlayerPrefs.GetInt("Item_Wing", 0) == 1;

            PlayerPrefs.SetInt("Item_Hourglass", 0);
            PlayerPrefs.SetInt("Item_Magnifier", 0);
            PlayerPrefs.SetInt("Item_Stamp", 0);
            PlayerPrefs.SetInt("Item_Wing", 0);
            PlayerPrefs.Save();
        }

        private void SetupSpritesIfMissing()
        {
            if (circleSprite == null) circleSprite = RuntimeShapeSpriteFactory.CreateCircle(256);
            if (squareSprite == null) squareSprite = RuntimeShapeSpriteFactory.CreateSquare(256);
            if (triangleSprite == null) triangleSprite = RuntimeShapeSpriteFactory.CreateTriangle(256);
            if (hexagonSprite == null) hexagonSprite = RuntimeShapeSpriteFactory.CreateHexagon(256);
        }

        private void SetupMailboxes()
        {
            for (int i = 0; i < mailboxButtons.Count && i < definitions.Length; i++)
            {
                StampDefinition def = definitions[i];
                Sprite sp = GetSpriteByType(def.shapeType);
                mailboxButtons[i].Initialize(def, sp, OnMailboxClicked);
            }
        }

        private void SetupPauseMenu()
        {
            if (pauseOverlay != null) pauseOverlay.SetActive(false);

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(TogglePause);
            }

            if (quitToTitleButton != null)
            {
                quitToTitleButton.onClick.RemoveAllListeners();
                quitToTitleButton.onClick.AddListener(() =>
                {
                    Time.timeScale = 1f;
                    if (Application.CanStreamedLevelBeLoaded(titleSceneName))
                        SceneManager.LoadScene(titleSceneName);
                });
            }
        }

        private void OnMailboxClicked(StampShapeType selectedShape)
        {
            if (isPaused || isGameOver) return;

            if (selectedShape == currentTargetShape)
            {
                int multiplier = hasDoubleStamp ? 2 : 1;
                currentStreak += multiplier;
                sortedCount += multiplier;
                if (currentStreak > maxStreak) maxStreak = currentStreak;

                int earned = (basePointsPerLetter + (currentStreak - 1) * streakBonusPoints) * multiplier;
                currentScore += earned;

                if (hudView != null)
                {
                    hudView.UpdateScore(currentScore);
                    hudView.UpdateStreak(currentStreak);
                }

                SpawnNextLetter();
            }
            else
            {
                if (hasWingShield)
                {
                    hasWingShield = false;
                    if (stampCardView != null) stampCardView.PlayWrongShake();
                    return;
                }

                currentStreak = 0;
                remainingTime = Mathf.Max(0f, remainingTime - wrongPenaltySeconds);

                if (hudView != null)
                {
                    hudView.UpdateStreak(currentStreak);
                    hudView.UpdateTimer(remainingTime, maxTime);
                }

                if (stampCardView != null)
                {
                    stampCardView.PlayWrongShake();
                }

                if (remainingTime <= 0f)
                {
                    FinishGame();
                }
            }
        }

        private void SpawnNextLetter()
        {
            int idx = Random.Range(0, definitions.Length);
            StampDefinition nextDef = definitions[idx];
            currentTargetShape = nextDef.shapeType;

            if (stampCardView != null)
            {
                stampCardView.SetStamp(nextDef, GetSpriteByType(nextDef.shapeType), hasMagnifier);
            }
        }

        private Sprite GetSpriteByType(StampShapeType type)
        {
            switch (type)
            {
                case StampShapeType.Circle: return circleSprite;
                case StampShapeType.Square: return squareSprite;
                case StampShapeType.Triangle: return triangleSprite;
                case StampShapeType.Hexagon: return hexagonSprite;
                default: return circleSprite;
            }
        }

        private void TogglePause()
        {
            if (isGameOver) return;
            isPaused = !isPaused;
            if (pauseOverlay != null)
            {
                pauseOverlay.SetActive(isPaused);
            }
        }

        private void FinishGame()
        {
            if (isGameOver) return;
            isGameOver = true;

            int bestScore = PlayerPrefs.GetInt("BestScore", 0);
            if (currentScore > bestScore)
            {
                PlayerPrefs.SetInt("BestScore", currentScore);
            }

            int earnedCoins = Mathf.Max(10, currentScore / 10);
            int totalCoins = PlayerPrefs.GetInt("Coins", 260) + earnedCoins;

            PlayerPrefs.SetInt("LastScore", currentScore);
            PlayerPrefs.SetInt("LastMaxStreak", maxStreak);
            PlayerPrefs.SetInt("LastSortedCount", sortedCount);
            PlayerPrefs.SetInt("LastEarnedCoins", earnedCoins);
            PlayerPrefs.SetInt("Coins", totalCoins);
            PlayerPrefs.Save();

            if (Application.CanStreamedLevelBeLoaded(endingSceneName))
            {
                SceneManager.LoadScene(endingSceneName);
            }
            else
            {
                Debug.Log($"[PlayScene] 게임 종료! 점수: {currentScore}, 획득 동전: {earnedCoins}");
            }
        }
    }

    public static class RuntimeShapeSpriteFactory
    {
        public static Sprite CreateCircle(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.45f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(r - dist + 1f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        public static Sprite CreateSquare(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int pad = Mathf.RoundToInt(size * 0.1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = x >= pad && x < size - pad && y >= pad && y < size - pad;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        public static Sprite CreateTriangle(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 a = new Vector2(size * 0.5f, size * 0.88f);
            Vector2 b = new Vector2(size * 0.1f, size * 0.14f);
            Vector2 c = new Vector2(size * 0.9f, size * 0.14f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside = PointInTriangle(new Vector2(x, y), a, b, c);
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        public static Sprite CreateHexagon(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.45f;

            Vector2[] verts = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float rad = Mathf.Deg2Rad * (60f * i);
                verts[i] = center + new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    bool inside = false;
                    for (int i = 0; i < 6; i++)
                    {
                        if (PointInTriangle(p, center, verts[i], verts[(i + 1) % 6]))
                        {
                            inside = true;
                            break;
                        }
                    }
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            return !(hasNeg && hasPos);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }
    }
}
