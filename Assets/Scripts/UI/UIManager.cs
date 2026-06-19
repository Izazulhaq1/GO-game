using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Manages all UI screens and elements.
/// Creates UI entirely through code:
/// - Main Menu (Play vs Player, Play vs AI, Exit)
/// - Difficulty Selection
/// - In-Game HUD (turn indicator, scores, buttons)
/// - Game Over overlay
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    // Canvas
    private Canvas mainCanvas;

    // UI Panels
    private GameObject mainMenuPanel;
    private GameObject difficultyPanel;
    private GameObject gameHudPanel;
    private GameObject gameOverPanel;

    // HUD elements (need to update these)
    private Text turnIndicatorText;
    private Text blackScoreText;
    private Text whiteScoreText;
    private Text blackCapturesText;
    private Text whiteCapturesText;
    private Text aiThinkingText;
    private Image turnColorIndicator;

    // Game over elements
    private Text gameOverTitleText;
    private Text gameOverScoreText;

    // Current selected mode
    private GameMode selectedMode;

    // Colors
    private Color primaryColor = new Color(0.2f, 0.55f, 0.35f);     // Green
    private Color secondaryColor = new Color(0.3f, 0.35f, 0.5f);    // Blue-gray
    private Color dangerColor = new Color(0.7f, 0.25f, 0.2f);       // Red
    private Color darkBg = new Color(0.12f, 0.14f, 0.18f, 0.95f);   // Dark overlay
    private Color panelBg = new Color(0.18f, 0.2f, 0.25f, 0.92f);   // Panel background
    private Color textWhite = new Color(0.95f, 0.95f, 0.95f);
    private Color textGold = new Color(1f, 0.85f, 0.4f);

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        CreateUI();
        SubscribeToEvents();
        ShowMainMenu();
    }

    /// <summary>
    /// Subscribe to GameManager events for UI updates.
    /// </summary>
    private void SubscribeToEvents()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnTurnChanged += UpdateTurnIndicator;
            GameManager.Instance.OnStonePlaced += OnStonePlaced;
            GameManager.Instance.OnStonesCaptured += OnStonesCaptured;
            GameManager.Instance.OnGameOver += ShowGameOver;
            GameManager.Instance.OnGameStarted += OnGameStarted;
            GameManager.Instance.OnGameReset += OnGameReset;
        }
    }

    /// <summary>
    /// Create the complete UI hierarchy.
    /// </summary>
    private void CreateUI()
    {
        mainCanvas = UIFactory.CreateCanvas("GameCanvas");
        
        CreateMainMenu();
        CreateDifficultySelection();
        CreateGameHUD();
        CreateGameOverOverlay();
    }

    // =========== MAIN MENU ===========

    /// <summary>
    /// Create the main menu screen.
    /// </summary>
    private void CreateMainMenu()
    {
        // Full screen background
        mainMenuPanel = new GameObject("MainMenuPanel");
        mainMenuPanel.transform.SetParent(mainCanvas.transform, false);
        Image bgImage = mainMenuPanel.AddComponent<Image>();
        bgImage.color = darkBg;
        RectTransform bgRect = mainMenuPanel.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Content layout
        VerticalLayoutGroup layout = UIFactory.CreateVerticalLayout(
            mainMenuPanel.transform, "MenuContent", 20f);

        // Title
        GameObject titleContainer = new GameObject("TitleContainer");
        titleContainer.transform.SetParent(layout.transform, false);
        RectTransform titleRect = titleContainer.AddComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(600, 120);
        
        Text title = UIFactory.CreateText(titleContainer.transform, "Title", "碁  GO",
            72, textGold, TextAnchor.MiddleCenter, FontStyle.Bold);

        // Subtitle
        GameObject subContainer = new GameObject("SubContainer");
        subContainer.transform.SetParent(layout.transform, false);
        RectTransform subRect = subContainer.AddComponent<RectTransform>();
        subRect.sizeDelta = new Vector2(600, 40);
        
        UIFactory.CreateText(subContainer.transform, "Subtitle", "The Ancient Game of Strategy",
            22, new Color(0.7f, 0.7f, 0.75f), TextAnchor.MiddleCenter, FontStyle.Italic);

        // Spacer
        CreateSpacer(layout.transform, 30f);

        // Player vs Player button
        Button pvpButton = UIFactory.CreateButton(layout.transform, "PvPButton",
            "⬤  Player vs Player  ⬤", primaryColor, textWhite, 28, new Vector2(380, 65));
        pvpButton.onClick.AddListener(() => {
            AudioManager.Instance?.PlayButtonClick();
            selectedMode = GameMode.PlayerVsPlayer;
            ShowDifficultySelection();
        });

        // Player vs AI button
        Button aiButton = UIFactory.CreateButton(layout.transform, "AIButton",
            "🤖  Player vs AI  🤖", secondaryColor, textWhite, 28, new Vector2(380, 65));
        aiButton.onClick.AddListener(() => {
            AudioManager.Instance?.PlayButtonClick();
            selectedMode = GameMode.PlayerVsAI;
            ShowDifficultySelection();
        });

        // Spacer
        CreateSpacer(layout.transform, 20f);

        // Exit button
        Button exitButton = UIFactory.CreateButton(layout.transform, "ExitButton",
            "Exit", dangerColor, textWhite, 24, new Vector2(200, 50));
        exitButton.onClick.AddListener(() => {
            AudioManager.Instance?.PlayButtonClick();
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        });
    }

    // =========== DIFFICULTY SELECTION ===========

    /// <summary>
    /// Create the difficulty selection screen.
    /// </summary>
    private void CreateDifficultySelection()
    {
        difficultyPanel = new GameObject("DifficultyPanel");
        difficultyPanel.transform.SetParent(mainCanvas.transform, false);
        Image bgImage = difficultyPanel.AddComponent<Image>();
        bgImage.color = darkBg;
        RectTransform bgRect = difficultyPanel.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        VerticalLayoutGroup layout = UIFactory.CreateVerticalLayout(
            difficultyPanel.transform, "DiffContent", 20f);

        // Title
        GameObject titleContainer = new GameObject("DiffTitle");
        titleContainer.transform.SetParent(layout.transform, false);
        RectTransform titleRect = titleContainer.AddComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(500, 80);
        UIFactory.CreateText(titleContainer.transform, "Title", "Select Board Size",
            42, textGold, TextAnchor.MiddleCenter, FontStyle.Bold);

        CreateSpacer(layout.transform, 20f);

        // Easy (9x9)
        Button easyBtn = UIFactory.CreateButton(layout.transform, "EasyButton",
            "Easy  (9 × 9)", new Color(0.2f, 0.6f, 0.3f), textWhite, 28, new Vector2(350, 65));
        easyBtn.onClick.AddListener(() => StartGameWithDifficulty(DifficultyLevel.Easy));

        // Medium (13x13)
        Button medBtn = UIFactory.CreateButton(layout.transform, "MediumButton",
            "Medium  (13 × 13)", new Color(0.6f, 0.5f, 0.2f), textWhite, 28, new Vector2(350, 65));
        medBtn.onClick.AddListener(() => StartGameWithDifficulty(DifficultyLevel.Medium));

        // Hard (19x19)
        Button hardBtn = UIFactory.CreateButton(layout.transform, "HardButton",
            "Hard  (19 × 19)", new Color(0.65f, 0.25f, 0.2f), textWhite, 28, new Vector2(350, 65));
        hardBtn.onClick.AddListener(() => StartGameWithDifficulty(DifficultyLevel.Hard));

        CreateSpacer(layout.transform, 20f);

        // Back button
        Button backBtn = UIFactory.CreateButton(layout.transform, "BackButton",
            "← Back", new Color(0.4f, 0.4f, 0.45f), textWhite, 22, new Vector2(200, 45));
        backBtn.onClick.AddListener(() => {
            AudioManager.Instance?.PlayButtonClick();
            ShowMainMenu();
        });

        difficultyPanel.SetActive(false);
    }

    // =========== GAME HUD ===========

    /// <summary>
    /// Create the in-game heads-up display.
    /// </summary>
    private void CreateGameHUD()
    {
        gameHudPanel = new GameObject("GameHUD");
        gameHudPanel.transform.SetParent(mainCanvas.transform, false);
        RectTransform hudRect = gameHudPanel.AddComponent<RectTransform>();
        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.offsetMin = Vector2.zero;
        hudRect.offsetMax = Vector2.zero;

        // Top bar
        CreateTopBar();
        
        // Side panel for scores
        CreateSidePanel();
        
        // Bottom buttons
        CreateBottomButtons();

        gameHudPanel.SetActive(false);
    }

    /// <summary>
    /// Create the top bar showing current turn.
    /// </summary>
    private void CreateTopBar()
    {
        RectTransform topBar = UIFactory.CreatePanel(gameHudPanel.transform, "TopBar",
            panelBg, new Vector2(0.25f, 0.92f), new Vector2(0.75f, 1f),
            new Vector2(0, -5), new Vector2(0, -5));

        // Turn color indicator (small circle)
        GameObject indicatorObj = new GameObject("TurnColorIndicator");
        indicatorObj.transform.SetParent(topBar, false);
        turnColorIndicator = indicatorObj.AddComponent<Image>();
        turnColorIndicator.color = Color.black;
        RectTransform indRect = indicatorObj.GetComponent<RectTransform>();
        indRect.anchorMin = new Vector2(0.05f, 0.2f);
        indRect.anchorMax = new Vector2(0.05f, 0.8f);
        indRect.sizeDelta = new Vector2(30, 0);
        indRect.anchoredPosition = new Vector2(30, 0);

        // Turn text
        turnIndicatorText = UIFactory.CreateText(topBar, "TurnText", "Black's Turn",
            28, textWhite, TextAnchor.MiddleCenter, FontStyle.Bold);

        // AI thinking indicator
        GameObject aiThinkingObj = new GameObject("AIThinking");
        aiThinkingObj.transform.SetParent(topBar, false);
        RectTransform aiRect = aiThinkingObj.AddComponent<RectTransform>();
        aiRect.anchorMin = new Vector2(0f, -0.8f);
        aiRect.anchorMax = new Vector2(1f, 0f);
        aiRect.offsetMin = Vector2.zero;
        aiRect.offsetMax = Vector2.zero;
        
        aiThinkingText = aiThinkingObj.AddComponent<Text>();
        aiThinkingText.text = "AI is thinking...";
        aiThinkingText.fontSize = 18;
        aiThinkingText.color = new Color(1f, 0.9f, 0.5f);
        aiThinkingText.alignment = TextAnchor.MiddleCenter;
        aiThinkingText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        aiThinkingObj.SetActive(false);
    }

    /// <summary>
    /// Create the side panel showing scores and captures.
    /// </summary>
    private void CreateSidePanel()
    {
        RectTransform sidePanel = UIFactory.CreatePanel(gameHudPanel.transform, "SidePanel",
            panelBg, new Vector2(0f, 0.3f), new Vector2(0.15f, 0.85f),
            new Vector2(10, 0), new Vector2(-5, 0));

        // Black info
        GameObject blackSection = new GameObject("BlackSection");
        blackSection.transform.SetParent(sidePanel, false);
        RectTransform blackRect = blackSection.AddComponent<RectTransform>();
        blackRect.anchorMin = new Vector2(0, 0.55f);
        blackRect.anchorMax = new Vector2(1, 1f);
        blackRect.offsetMin = new Vector2(10, 5);
        blackRect.offsetMax = new Vector2(-10, -10);

        UIFactory.CreateText(blackSection.transform, "BlackLabel", "⬛ BLACK",
            18, new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperCenter, FontStyle.Bold);

        // Black captures
        GameObject blackCapObj = new GameObject("BlackCaptures");
        blackCapObj.transform.SetParent(blackSection.transform, false);
        RectTransform bcRect = blackCapObj.AddComponent<RectTransform>();
        bcRect.anchorMin = new Vector2(0, 0.2f);
        bcRect.anchorMax = new Vector2(1, 0.6f);
        bcRect.offsetMin = Vector2.zero;
        bcRect.offsetMax = Vector2.zero;
        
        blackCapturesText = blackCapObj.AddComponent<Text>();
        blackCapturesText.text = "Captures: 0";
        blackCapturesText.fontSize = 16;
        blackCapturesText.color = textWhite;
        blackCapturesText.alignment = TextAnchor.MiddleCenter;
        blackCapturesText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Black score
        GameObject blackScoreObj = new GameObject("BlackScore");
        blackScoreObj.transform.SetParent(blackSection.transform, false);
        RectTransform bsRect = blackScoreObj.AddComponent<RectTransform>();
        bsRect.anchorMin = new Vector2(0, 0f);
        bsRect.anchorMax = new Vector2(1, 0.3f);
        bsRect.offsetMin = Vector2.zero;
        bsRect.offsetMax = Vector2.zero;
        
        blackScoreText = blackScoreObj.AddComponent<Text>();
        blackScoreText.text = "";
        blackScoreText.fontSize = 14;
        blackScoreText.color = textGold;
        blackScoreText.alignment = TextAnchor.MiddleCenter;
        blackScoreText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Divider
        UIFactory.CreatePanel(sidePanel, "Divider",
            new Color(0.5f, 0.5f, 0.55f, 0.5f),
            new Vector2(0.1f, 0.48f), new Vector2(0.9f, 0.52f));

        // White info
        GameObject whiteSection = new GameObject("WhiteSection");
        whiteSection.transform.SetParent(sidePanel, false);
        RectTransform whiteRect = whiteSection.AddComponent<RectTransform>();
        whiteRect.anchorMin = new Vector2(0, 0f);
        whiteRect.anchorMax = new Vector2(1, 0.45f);
        whiteRect.offsetMin = new Vector2(10, 10);
        whiteRect.offsetMax = new Vector2(-10, -5);

        UIFactory.CreateText(whiteSection.transform, "WhiteLabel", "⬜ WHITE",
            18, new Color(0.85f, 0.85f, 0.85f), TextAnchor.UpperCenter, FontStyle.Bold);

        // White captures
        GameObject whiteCapObj = new GameObject("WhiteCaptures");
        whiteCapObj.transform.SetParent(whiteSection.transform, false);
        RectTransform wcRect = whiteCapObj.AddComponent<RectTransform>();
        wcRect.anchorMin = new Vector2(0, 0.2f);
        wcRect.anchorMax = new Vector2(1, 0.6f);
        wcRect.offsetMin = Vector2.zero;
        wcRect.offsetMax = Vector2.zero;
        
        whiteCapturesText = whiteCapObj.AddComponent<Text>();
        whiteCapturesText.text = "Captures: 0";
        whiteCapturesText.fontSize = 16;
        whiteCapturesText.color = textWhite;
        whiteCapturesText.alignment = TextAnchor.MiddleCenter;
        whiteCapturesText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // White score
        GameObject whiteScoreObj = new GameObject("WhiteScore");
        whiteScoreObj.transform.SetParent(whiteSection.transform, false);
        RectTransform wsRect = whiteScoreObj.AddComponent<RectTransform>();
        wsRect.anchorMin = new Vector2(0, 0f);
        wsRect.anchorMax = new Vector2(1, 0.3f);
        wsRect.offsetMin = Vector2.zero;
        wsRect.offsetMax = Vector2.zero;
        
        whiteScoreText = whiteScoreObj.AddComponent<Text>();
        whiteScoreText.text = "(+6.5 komi)";
        whiteScoreText.fontSize = 14;
        whiteScoreText.color = textGold;
        whiteScoreText.alignment = TextAnchor.MiddleCenter;
        whiteScoreText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    /// <summary>
    /// Create bottom action buttons (Pass, Restart, Menu).
    /// </summary>
  private void CreateBottomButtons()
{
    // Bottom bar
    RectTransform bottomBar = UIFactory.CreatePanel(gameHudPanel.transform, "BottomBar",
        panelBg, new Vector2(0.2f, 0f), new Vector2(0.8f, 0.07f),
        new Vector2(0, 8), new Vector2(0, 0));

    // Horizontal layout for buttons
    HorizontalLayoutGroup hLayout = bottomBar.gameObject.AddComponent<HorizontalLayoutGroup>();
    hLayout.spacing = 15;
    hLayout.childAlignment = TextAnchor.MiddleCenter;
    hLayout.childControlWidth = false;
    hLayout.childControlHeight = false;
    hLayout.childForceExpandWidth = false;
    hLayout.childForceExpandHeight = false;
    hLayout.padding = new RectOffset(15, 15, 8, 8);

    // Pass button
    Button passBtn = UIFactory.CreateButton(bottomBar.transform, "PassButton",
        "Pass", new Color(0.5f, 0.45f, 0.2f), textWhite, 22, new Vector2(140, 45));
    passBtn.onClick.AddListener(() => {
        PlayButtonSound();
        GameObject gmObj = GameObject.Find("GameManager");
        if (gmObj != null)
        {
            GameManager gm = gmObj.GetComponent<GameManager>();
            if (gm != null) gm.PassTurn();
        }
    });

    // Menu button
    Button menuBtn = UIFactory.CreateButton(bottomBar.transform, "MenuButton",
        "Menu", dangerColor, textWhite, 22, new Vector2(140, 45));
    menuBtn.onClick.AddListener(() => {
        PlayButtonSound();
        GameObject gmObj = GameObject.Find("GameManager");
        if (gmObj != null)
        {
            GameManager gm = gmObj.GetComponent<GameManager>();
            if (gm != null) gm.ReturnToMenu();
        }
        ShowMainMenu();
    });
}

/// <summary>
/// Play button click sound safely.
/// </summary>
private void PlayButtonSound()
{
    GameObject audioObj = GameObject.Find("AudioManager");
    if (audioObj != null)
    {
        var method = audioObj.GetComponent<MonoBehaviour>()?.GetType().GetMethod("PlayButtonClick");
        if (method != null) method.Invoke(audioObj.GetComponent<MonoBehaviour>(), null);
    }
}

    // =========== GAME OVER OVERLAY ===========

    /// <summary>
    /// Create the game over overlay panel.
    /// </summary>
    private void CreateGameOverOverlay()
    {
        gameOverPanel = new GameObject("GameOverPanel");
        gameOverPanel.transform.SetParent(mainCanvas.transform, false);
        Image bgImage = gameOverPanel.AddComponent<Image>();
        bgImage.color = new Color(0, 0, 0, 0.75f);
        RectTransform bgRect = gameOverPanel.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Center panel
        RectTransform centerPanel = UIFactory.CreatePanel(gameOverPanel.transform, "CenterPanel",
            panelBg, new Vector2(0.3f, 0.25f), new Vector2(0.7f, 0.75f));

        VerticalLayoutGroup layout = UIFactory.CreateVerticalLayout(
            centerPanel, "GOContent", 15f);

        // Title
        GameObject titleObj = new GameObject("GOTitle");
        titleObj.transform.SetParent(layout.transform, false);
        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(400, 60);
        
        gameOverTitleText = UIFactory.CreateText(titleObj.transform, "TitleText", "Game Over",
            40, textGold, TextAnchor.MiddleCenter, FontStyle.Bold);

        // Score display
        GameObject scoreObj = new GameObject("ScoreDisplay");
        scoreObj.transform.SetParent(layout.transform, false);
        RectTransform scoreRect = scoreObj.AddComponent<RectTransform>();
        scoreRect.sizeDelta = new Vector2(400, 100);
        
        gameOverScoreText = UIFactory.CreateText(scoreObj.transform, "ScoreText", "",
            24, textWhite, TextAnchor.MiddleCenter);

        CreateSpacer(layout.transform, 10f);

        // Play Again button
        Button playAgainBtn = UIFactory.CreateButton(layout.transform, "PlayAgainButton",
            "Play Again", primaryColor, textWhite, 26, new Vector2(280, 55));
        playAgainBtn.onClick.AddListener(() => {
            AudioManager.Instance?.PlayButtonClick();
            gameOverPanel.SetActive(false);
            GameManager.Instance?.RestartGame();
        });

        // Main Menu button
        Button mainMenuBtn = UIFactory.CreateButton(layout.transform, "MainMenuButton",
            "Main Menu", secondaryColor, textWhite, 24, new Vector2(280, 50));
        mainMenuBtn.onClick.AddListener(() => {
            AudioManager.Instance?.PlayButtonClick();
            gameOverPanel.SetActive(false);
            GameManager.Instance?.ReturnToMenu();
            ShowMainMenu();
        });

        gameOverPanel.SetActive(false);
    }

    // =========== SCREEN MANAGEMENT ===========

    /// <summary>
    /// Show the main menu, hide everything else.
    /// </summary>
    private void ShowMainMenu()
    {
        mainMenuPanel.SetActive(true);
        difficultyPanel.SetActive(false);
        gameHudPanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    /// <summary>
    /// Show difficulty selection screen.
    /// </summary>
    private void ShowDifficultySelection()
    {
        mainMenuPanel.SetActive(false);
        difficultyPanel.SetActive(true);
        gameHudPanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    /// <summary>
    /// Start a game with the selected difficulty.
    /// </summary>
    private void StartGameWithDifficulty(DifficultyLevel difficulty)
    {
        AudioManager.Instance?.PlayButtonClick();
        
        mainMenuPanel.SetActive(false);
        difficultyPanel.SetActive(false);
        gameHudPanel.SetActive(true);
        gameOverPanel.SetActive(false);

        // Reset HUD
        blackCapturesText.text = "Captures: 0";
        whiteCapturesText.text = "Captures: 0";
        blackScoreText.text = "";
        whiteScoreText.text = "(+6.5 komi)";

        GameManager.Instance?.StartGame(selectedMode, difficulty);
    }

    /// <summary>
    /// Show the game HUD (called when game starts).
    /// </summary>
    private void OnGameStarted()
    {
        // HUD is already shown by StartGameWithDifficulty
    }

    /// <summary>
    /// Handle game reset.
    /// </summary>
    private void OnGameReset()
    {
        gameOverPanel.SetActive(false);
        
        // Reset capture counts
        if (blackCapturesText != null) blackCapturesText.text = "Captures: 0";
        if (whiteCapturesText != null) whiteCapturesText.text = "Captures: 0";
        if (blackScoreText != null) blackScoreText.text = "";
        if (whiteScoreText != null) whiteScoreText.text = "(+6.5 komi)";
    }

    /// <summary>
    /// Update the turn indicator display.
    /// </summary>
    private void UpdateTurnIndicator(StoneColor currentPlayer)
    {
        if (turnIndicatorText == null) return;

        string playerName = currentPlayer == StoneColor.Black ? "Black" : "White";
        
        if (GameManager.Instance.CurrentMode == GameMode.PlayerVsAI)
        {
            if (currentPlayer == StoneColor.Black)
                turnIndicatorText.text = $"{playerName}'s Turn (You)";
            else
                turnIndicatorText.text = $"{playerName}'s Turn (AI)";
        }
        else
        {
            turnIndicatorText.text = $"{playerName}'s Turn";
        }

        // Update color indicator
        if (turnColorIndicator != null)
        {
            turnColorIndicator.color = currentPlayer == StoneColor.Black ? 
                Color.black : Color.white;
        }

        // Show/hide AI thinking indicator
        if (aiThinkingText != null)
        {
            aiThinkingText.gameObject.SetActive(
                GameManager.Instance.CurrentMode == GameMode.PlayerVsAI && 
                GameManager.Instance.IsAIThinking);
        }
    }

    /// <summary>
    /// Update captures display when a stone is placed.
    /// </summary>
    private void OnStonePlaced(int x, int y, StoneColor color)
    {
        UpdateCapturesDisplay();
    }

    /// <summary>
    /// Update captures display when stones are captured.
    /// </summary>
    private void OnStonesCaptured(System.Collections.Generic.List<BoardPosition> captured)
    {
        UpdateCapturesDisplay();
    }

    /// <summary>
    /// Refresh the captures display from game logic.
    /// </summary>
    private void UpdateCapturesDisplay()
    {
        if (GameManager.Instance?.Logic == null) return;

        if (blackCapturesText != null)
            blackCapturesText.text = $"Captures: {GameManager.Instance.Logic.BlackCaptures}";
        if (whiteCapturesText != null)
            whiteCapturesText.text = $"Captures: {GameManager.Instance.Logic.WhiteCaptures}";
    }

    /// <summary>
    /// Show the game over overlay with final scores.
    /// </summary>
    private void ShowGameOver(float blackScore, float whiteScore)
    {
        gameOverPanel.SetActive(true);

        string winner = blackScore > whiteScore ? "Black Wins!" : "White Wins!";
        if (Mathf.Approximately(blackScore, whiteScore))
            winner = "It's a Tie!";

        if (gameOverTitleText != null)
            gameOverTitleText.text = winner;

        if (gameOverScoreText != null)
        {
            gameOverScoreText.text = $"Black: {blackScore:F1}\nWhite: {whiteScore:F1}\n(Komi: 6.5)";
        }

        // Update side panel scores too
        if (blackScoreText != null)
            blackScoreText.text = $"Score: {blackScore:F1}";
        if (whiteScoreText != null)
            whiteScoreText.text = $"Score: {whiteScore:F1}";
    }

    private void Update()
    {
        // Update AI thinking indicator
        if (aiThinkingText != null && gameHudPanel.activeSelf)
        {
            bool shouldShow = GameManager.Instance != null && 
                              GameManager.Instance.IsAIThinking;
            if (aiThinkingText.gameObject.activeSelf != shouldShow)
            {
                aiThinkingText.gameObject.SetActive(shouldShow);
            }
            
            // Animate the dots
            if (shouldShow)
            {
                int dots = ((int)(Time.time * 3f)) % 4;
                aiThinkingText.text = "AI is thinking" + new string('.', dots);
            }
        }
    }

    /// <summary>
    /// Create an empty spacer element for layout spacing.
    /// </summary>
    private void CreateSpacer(Transform parent, float height)
    {
        GameObject spacer = new GameObject("Spacer");
        spacer.transform.SetParent(parent, false);
        RectTransform rect = spacer.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(10, height);
        
        // Need a LayoutElement for the spacer to work in layout groups
        LayoutElement layoutElement = spacer.AddComponent<LayoutElement>();
        layoutElement.minHeight = height;
        layoutElement.preferredHeight = height;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnTurnChanged -= UpdateTurnIndicator;
            GameManager.Instance.OnStonePlaced -= OnStonePlaced;
            GameManager.Instance.OnStonesCaptured -= OnStonesCaptured;
            GameManager.Instance.OnGameOver -= ShowGameOver;
            GameManager.Instance.OnGameStarted -= OnGameStarted;
            GameManager.Instance.OnGameReset -= OnGameReset;
        }
    }
}