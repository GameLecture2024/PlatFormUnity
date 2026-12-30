#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class AppleGameSceneBuilder : EditorWindow
{
    private const int COLS = 17;
    private const int ROWS = 10;

    [MenuItem("Tools/Apple Game/Build Apple Game Scene")]
    public static void BuildAppleGameScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = new Color(0.09f, 0.78f, 0.39f, 1f);
            Camera.main.orthographic = true;
        }

        // EventSystem (New Input System)
        GameObject eventSystemGo = new GameObject("EventSystem");
        eventSystemGo.AddComponent<EventSystem>();
        eventSystemGo.AddComponent<InputSystemUIInputModule>();

        // Canvas (1280x720)
        GameObject canvasGo = new GameObject("AppleGameCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        Font defaultFont = GetKoreanCompatibleFont();
        Sprite circleSprite = CreateCircleSprite(128);
        Sprite rectSprite = CreateRectSprite(16);

        // 1. 외곽 초록 프레임
        GameObject outerFrame = CreateUIObject("OuterFrame", canvasGo.transform);
        StretchFull(outerFrame.GetComponent<RectTransform>());
        Image outerImg = outerFrame.AddComponent<Image>();
        outerImg.color = new Color(0.094f, 0.780f, 0.392f, 1f);

        // 2. 내부 게임 보드 영역
        GameObject boardGo = CreateUIObject("GameBoard", outerFrame.transform);
        RectTransform boardRect = boardGo.GetComponent<RectTransform>();
        boardRect.anchorMin = new Vector2(0.5f, 0.5f);
        boardRect.anchorMax = new Vector2(0.5f, 0.5f);
        boardRect.pivot = new Vector2(0.5f, 0.5f);
        boardRect.anchoredPosition = new Vector2(0f, 12f);
        boardRect.sizeDelta = new Vector2(1184f, 612f);

        Image boardImg = boardGo.AddComponent<Image>();
        boardImg.sprite = rectSprite;
        boardImg.color = new Color(0.976f, 0.992f, 0.976f, 1f);

        Outline boardOutline = boardGo.AddComponent<Outline>();
        boardOutline.effectColor = new Color(0.067f, 0.620f, 0.306f, 1f);
        boardOutline.effectDistance = new Vector2(3f, -3f);

        // 3. 우측 상단 점수
        GameObject scoreGo = CreateUIObject("ScoreText", boardGo.transform);
        RectTransform scoreRect = scoreGo.GetComponent<RectTransform>();
        scoreRect.anchorMin = new Vector2(0.5f, 0.5f);
        scoreRect.anchorMax = new Vector2(0.5f, 0.5f);
        scoreRect.anchoredPosition = new Vector2(552f, 272f);
        scoreRect.sizeDelta = new Vector2(80f, 40f);

        Text scoreText = scoreGo.AddComponent<Text>();
        scoreText.font = defaultFont;
        scoreText.text = "0";
        scoreText.fontSize = 26;
        scoreText.fontStyle = FontStyle.Bold;
        scoreText.alignment = TextAnchor.MiddleCenter;
        scoreText.color = new Color(0.298f, 0.686f, 0.314f, 1f);

        // 4. 우측 세로 타이머 슬라이더
        GameObject timerGo = CreateUIObject("TimerSlider", boardGo.transform);
        RectTransform timerRect = timerGo.GetComponent<RectTransform>();
        timerRect.anchorMin = new Vector2(0.5f, 0.5f);
        timerRect.anchorMax = new Vector2(0.5f, 0.5f);
        timerRect.anchoredPosition = new Vector2(552f, -15f);
        timerRect.sizeDelta = new Vector2(18f, 510f);

        Image timerBg = timerGo.AddComponent<Image>();
        timerBg.sprite = rectSprite;
        timerBg.color = new Color(0.910f, 0.961f, 0.914f, 1f);

        Outline timerOutline = timerGo.AddComponent<Outline>();
        timerOutline.effectColor = new Color(0.647f, 0.839f, 0.655f, 1f);
        timerOutline.effectDistance = new Vector2(2f, -2f);

        GameObject fillArea = CreateUIObject("Fill Area", timerGo.transform);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        StretchFull(fillAreaRect);
        fillAreaRect.offsetMin = new Vector2(2f, 2f);
        fillAreaRect.offsetMax = new Vector2(-2f, -2f);

        GameObject fillGo = CreateUIObject("Fill", fillArea.transform);
        RectTransform fillRect = fillGo.GetComponent<RectTransform>();
        StretchFull(fillRect);
        Image fillImg = fillGo.AddComponent<Image>();
        fillImg.sprite = rectSprite;
        fillImg.color = new Color(0.180f, 0.490f, 0.196f, 1f);

        Slider timerSlider = timerGo.AddComponent<Slider>();
        timerSlider.interactable = false;
        timerSlider.transition = Selectable.Transition.None;
        timerSlider.direction = Slider.Direction.BottomToTop;
        timerSlider.fillRect = fillRect;
        timerSlider.minValue = 0f;
        timerSlider.maxValue = 120f;
        timerSlider.value = 120f;

        // 5. 사과 그리드 컨테이너 (17 x 10)
        GameObject appleContainer = CreateUIObject("AppleGridContainer", boardGo.transform);
        RectTransform containerRect = appleContainer.GetComponent<RectTransform>();
        StretchFull(containerRect);

        float startX = -520f;
        float spacingX = 63f;
        float startY = 248f;
        float spacingY = 55f;

        for (int r = 0; r < ROWS; r++)
        {
            for (int c = 0; c < COLS; c++)
            {
                GameObject appleGo = CreateUIObject($"Apple_{r}_{c}", appleContainer.transform);
                RectTransform appleRect = appleGo.GetComponent<RectTransform>();
                appleRect.anchorMin = new Vector2(0.5f, 0.5f);
                appleRect.anchorMax = new Vector2(0.5f, 0.5f);
                appleRect.anchoredPosition = new Vector2(startX + c * spacingX, startY - r * spacingY);
                appleRect.sizeDelta = new Vector2(44f, 44f);

                Image appleImg = appleGo.AddComponent<Image>();
                appleImg.sprite = circleSprite;
                appleImg.color = new Color(0.90f, 0.22f, 0.21f, 1f);
                appleImg.raycastTarget = false;

                // 사과 잎 장식
                GameObject leafGo = CreateUIObject("Leaf", appleGo.transform);
                RectTransform leafRect = leafGo.GetComponent<RectTransform>();
                leafRect.anchoredPosition = new Vector2(4f, 22f);
                leafRect.sizeDelta = new Vector2(12f, 6f);
                leafRect.localRotation = Quaternion.Euler(0f, 0f, 20f);
                Image leafImg = leafGo.AddComponent<Image>();
                leafImg.sprite = circleSprite;
                leafImg.color = new Color(0.298f, 0.686f, 0.314f, 1f);
                leafImg.raycastTarget = false;

                // 숫자 텍스트
                GameObject numGo = CreateUIObject("NumText", appleGo.transform);
                RectTransform numRect = numGo.GetComponent<RectTransform>();
                StretchFull(numRect);
                Text numText = numGo.AddComponent<Text>();
                numText.font = defaultFont;
                numText.text = Random.Range(1, 10).ToString();
                numText.fontSize = 21;
                numText.fontStyle = FontStyle.Bold;
                numText.alignment = TextAnchor.MiddleCenter;
                numText.color = Color.white;
                numText.raycastTarget = false;

                AppleItem item = appleGo.AddComponent<AppleItem>();
                item.row = r;
                item.col = c;
                item.appleImage = appleImg;
                item.numberText = numText;
                item.rectTransform = appleRect;
            }
        }

        // 6. 드래그 선택 영역 박스
        GameObject selGo = CreateUIObject("SelectionBox", boardGo.transform);
        RectTransform selRect = selGo.GetComponent<RectTransform>();
        selRect.anchorMin = new Vector2(0.5f, 0.5f);
        selRect.anchorMax = new Vector2(0.5f, 0.5f);
        selRect.sizeDelta = Vector2.zero;

        Image selImg = selGo.AddComponent<Image>();
        selImg.sprite = rectSprite;
        selImg.color = new Color(1.0f, 0.85f, 0.15f, 0.30f);
        selImg.raycastTarget = false;

        Outline selOutline = selGo.AddComponent<Outline>();
        selOutline.effectColor = new Color(1.0f, 0.55f, 0.0f, 0.9f);
        selOutline.effectDistance = new Vector2(2f, -2f);
        selGo.SetActive(false);

        // 7. 하단 컨트롤 바 (Reset 버튼 및 BGM 라벨)
        GameObject resetBtnGo = CreateUIObject("ResetButton", outerFrame.transform);
        RectTransform resetRect = resetBtnGo.GetComponent<RectTransform>();
        resetRect.anchorMin = new Vector2(0.5f, 0.5f);
        resetRect.anchorMax = new Vector2(0.5f, 0.5f);
        resetRect.anchoredPosition = new Vector2(-536f, -326f);
        resetRect.sizeDelta = new Vector2(112f, 36f);

        Image resetImg = resetBtnGo.AddComponent<Image>();
        resetImg.sprite = rectSprite;
        resetImg.color = new Color(0.067f, 0.620f, 0.306f, 1f);

        Outline resetOutline = resetBtnGo.AddComponent<Outline>();
        resetOutline.effectColor = Color.white;
        resetOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Button resetBtn = resetBtnGo.AddComponent<Button>();
        resetBtn.targetGraphic = resetImg;

        GameObject resetTextGo = CreateUIObject("Text", resetBtnGo.transform);
        StretchFull(resetTextGo.GetComponent<RectTransform>());
        Text resetText = resetTextGo.AddComponent<Text>();
        resetText.font = defaultFont;
        resetText.text = "Reset";
        resetText.fontSize = 18;
        resetText.fontStyle = FontStyle.Bold;
        resetText.alignment = TextAnchor.MiddleCenter;
        resetText.color = Color.white;

        GameObject bgmLabelGo = CreateUIObject("BgmLabel", outerFrame.transform);
        RectTransform bgmRect = bgmLabelGo.GetComponent<RectTransform>();
        bgmRect.anchorMin = new Vector2(0.5f, 0.5f);
        bgmRect.anchorMax = new Vector2(0.5f, 0.5f);
        bgmRect.anchoredPosition = new Vector2(460f, -326f);
        bgmRect.sizeDelta = new Vector2(120f, 36f);

        Text bgmText = bgmLabelGo.AddComponent<Text>();
        bgmText.font = defaultFont;
        bgmText.text = "☑ BGM";
        bgmText.fontSize = 18;
        bgmText.fontStyle = FontStyle.Bold;
        bgmText.alignment = TextAnchor.MiddleCenter;
        bgmText.color = Color.white;

        // 8. 게임 오버 팝업 패널
        GameObject gameOverGo = CreateUIObject("GameOverPanel", canvasGo.transform);
        StretchFull(gameOverGo.GetComponent<RectTransform>());
        Image overlayImg = gameOverGo.AddComponent<Image>();
        overlayImg.color = new Color(0f, 0f, 0f, 0.65f);

        GameObject popupBox = CreateUIObject("PopupBox", gameOverGo.transform);
        RectTransform popupRect = popupBox.GetComponent<RectTransform>();
        popupRect.sizeDelta = new Vector2(420f, 240f);
        Image popupImg = popupBox.AddComponent<Image>();
        popupImg.sprite = rectSprite;
        popupImg.color = Color.white;

        GameObject titleGo = CreateUIObject("TitleText", popupBox.transform);
        RectTransform titleRect = titleGo.GetComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 65f);
        titleRect.sizeDelta = new Vector2(360f, 50f);
        Text titleText = titleGo.AddComponent<Text>();
        titleText.font = defaultFont;
        titleText.text = "시간 종료!";
        titleText.fontSize = 32;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = new Color(0.15f, 0.15f, 0.15f, 1f);

        GameObject finalScoreGo = CreateUIObject("FinalScoreText", popupBox.transform);
        RectTransform finalScoreRect = finalScoreGo.GetComponent<RectTransform>();
        finalScoreRect.anchoredPosition = new Vector2(0f, 5f);
        finalScoreRect.sizeDelta = new Vector2(360f, 45f);
        Text finalScoreText = finalScoreGo.AddComponent<Text>();
        finalScoreText.font = defaultFont;
        finalScoreText.text = "최종 점수: 0점";
        finalScoreText.fontSize = 24;
        finalScoreText.fontStyle = FontStyle.Bold;
        finalScoreText.alignment = TextAnchor.MiddleCenter;
        finalScoreText.color = new Color(0.094f, 0.780f, 0.392f, 1f);

        GameObject retryBtnGo = CreateUIObject("RetryButton", popupBox.transform);
        RectTransform retryRect = retryBtnGo.GetComponent<RectTransform>();
        retryRect.anchoredPosition = new Vector2(0f, -65f);
        retryRect.sizeDelta = new Vector2(180f, 46f);
        Image retryImg = retryBtnGo.AddComponent<Image>();
        retryImg.sprite = rectSprite;
        retryImg.color = new Color(0.094f, 0.780f, 0.392f, 1f);
        Button retryBtn = retryBtnGo.AddComponent<Button>();
        retryBtn.targetGraphic = retryImg;

        GameObject retryTextGo = CreateUIObject("Text", retryBtnGo.transform);
        StretchFull(retryTextGo.GetComponent<RectTransform>());
        Text retryText = retryTextGo.AddComponent<Text>();
        retryText.font = defaultFont;
        retryText.text = "다시 하기";
        retryText.fontSize = 20;
        retryText.fontStyle = FontStyle.Bold;
        retryText.alignment = TextAnchor.MiddleCenter;
        retryText.color = Color.white;

        gameOverGo.SetActive(false);

        // 9. 분리된 모듈별 컴포넌트 부착 및 연결
        // 9-1. AppleBoard (GameBoard 오브젝트에 부착)
        AppleBoard appleBoard = boardGo.AddComponent<AppleBoard>();
        appleBoard.rows = ROWS;
        appleBoard.cols = COLS;
        appleBoard.boardRect = boardRect;
        appleBoard.appleContainer = containerRect;

        // 9-2. AppleDragSelector (GameBoard 오브젝트에 부착)
        AppleDragSelector dragSelector = boardGo.AddComponent<AppleDragSelector>();
        dragSelector.boardRect = boardRect;
        dragSelector.selectionBox = selRect;
        dragSelector.selectionBoxImage = selImg;

        // 9-3. AppleGameHUD (AppleGameCanvas 오브젝트에 부착)
        AppleGameHUD gameHud = canvasGo.AddComponent<AppleGameHUD>();
        gameHud.scoreText = scoreText;
        gameHud.timerSlider = timerSlider;
        gameHud.resetButton = resetBtn;
        gameHud.gameOverPanel = gameOverGo;
        gameHud.finalScoreText = finalScoreText;
        gameHud.restartPopupButton = retryBtn;

        // 9-4. AppleGameManager (총괄 매니저 오브젝트)
        GameObject gmGo = new GameObject("AppleGameManager");
        AppleGameManager gm = gmGo.AddComponent<AppleGameManager>();
        gm.gameDuration = 120f;
        gm.board = appleBoard;
        gm.dragSelector = dragSelector;
        gm.hud = gameHud;

        Selection.activeGameObject = gmGo;
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("분할 모듈 기반 사과 게임 씬이 성공적으로 생성되었습니다!");
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        return go;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Font GetKoreanCompatibleFont()
    {
        string[] fontNames = { "Malgun Gothic", "AppleGothic", "NanumGothic", "Arial" };
        Font f = Font.CreateDynamicFontFromOSFont(fontNames, 20);
        return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private static Sprite CreateCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f;
        Vector2 center = new Vector2(r, r);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha = Mathf.Clamp01(r - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateRectSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] cols = new Color[size * size];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
#endif
