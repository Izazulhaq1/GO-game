using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Game mode enumeration.
/// </summary>
public enum GameMode
{
    PlayerVsPlayer,
    PlayerVsAI
}

/// <summary>
/// Difficulty level (determines board size).
/// </summary>
public enum DifficultyLevel
{
    Easy,    // 9x9
    Medium,  // 13x13
    Hard     // 19x19
}

/// <summary>
/// Central game manager that coordinates all game systems.
/// Handles game state, mode switching, turn management, and event routing.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Game state
    public GoLogic Logic { get; private set; }
    public GameMode CurrentMode { get; private set; }
    public DifficultyLevel CurrentDifficulty { get; private set; }
    public bool IsGameActive { get; private set; }
    public bool IsAIThinking { get; private set; }

    // Events
    public System.Action<int, int, StoneColor> OnStonePlaced;
    public System.Action<List<BoardPosition>> OnStonesCaptured;
    public System.Action<StoneColor> OnTurnChanged;
    public System.Action<float, float> OnGameOver;
    public System.Action OnGameStarted;
    public System.Action OnGameReset;
    public System.Action<int, int> OnHoverPosition;

    // Hover state
    private int lastHoverX = -1;
    private int lastHoverY = -1;

    // Cached references to avoid direct type dependency
    private MonoBehaviour audioManagerRef;
    private MonoBehaviour aiPlayerRef;
    private MonoBehaviour scoreCalculatorRef;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Find references safely after all objects are created
        StartCoroutine(FindReferencesDelayed());
    }

    /// <summary>
    /// Find other manager references after a short delay to ensure they exist.
    /// </summary>
    private IEnumerator FindReferencesDelayed()
    {
        yield return null; // Wait one frame

        audioManagerRef = FindManagerByName("AudioManager");
        aiPlayerRef = FindManagerByName("AIPlayer");
        scoreCalculatorRef = FindManagerByName("ScoreCalculator");
    }

    /// <summary>
    /// Find a manager MonoBehaviour by GameObject name.
    /// </summary>
    private MonoBehaviour FindManagerByName(string name)
    {
        GameObject obj = GameObject.Find(name);
        if (obj != null)
        {
            MonoBehaviour mb = obj.GetComponent<MonoBehaviour>();
            return mb;
        }
        return null;
    }

    /// <summary>
    /// Play a sound by calling method on AudioManager via reflection.
    /// This avoids compile-time dependency on AudioManager class.
    /// </summary>
    private void PlaySound(string methodName)
    {
        if (audioManagerRef == null)
        {
            GameObject obj = GameObject.Find("AudioManager");
            if (obj != null) audioManagerRef = obj.GetComponent<MonoBehaviour>();
        }

        if (audioManagerRef != null)
        {
            var method = audioManagerRef.GetType().GetMethod(methodName);
            if (method != null)
            {
                method.Invoke(audioManagerRef, null);
            }
        }
    }

    /// <summary>
    /// Get AI move via reflection to avoid compile dependency.
    /// </summary>
    private BoardPosition? GetAIMove()
    {
        if (aiPlayerRef == null)
        {
            GameObject obj = GameObject.Find("AIPlayer");
            if (obj != null) aiPlayerRef = obj.GetComponent<MonoBehaviour>();
        }

        if (aiPlayerRef != null)
        {
            var method = aiPlayerRef.GetType().GetMethod("GetMove");
            if (method != null)
            {
                object result = method.Invoke(aiPlayerRef, new object[] { Logic });
                if (result is BoardPosition?)
                {
                    return (BoardPosition?)result;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Calculate score via reflection to avoid compile dependency.
    /// </summary>
    private (float blackScore, float whiteScore) CalculateScore()
    {
        if (scoreCalculatorRef == null)
        {
            GameObject obj = GameObject.Find("ScoreCalculator");
            if (obj != null) scoreCalculatorRef = obj.GetComponent<MonoBehaviour>();
        }

        if (scoreCalculatorRef != null)
        {
            var method = scoreCalculatorRef.GetType().GetMethod("CalculateScore");
            if (method != null)
            {
                object result = method.Invoke(scoreCalculatorRef, new object[] { Logic });
                if (result is (float, float))
                {
                    return ((float, float))result;
                }
                // Handle ValueTuple
                var tupleType = result.GetType();
                var item1 = tupleType.GetField("Item1");
                var item2 = tupleType.GetField("Item2");
                if (item1 != null && item2 != null)
                {
                    float b = (float)item1.GetValue(result);
                    float w = (float)item2.GetValue(result);
                    return (b, w);
                }
            }
        }

        // Fallback simple scoring
        return FallbackScore();
    }

    /// <summary>
    /// Simple fallback scoring if ScoreCalculator is not available.
    /// </summary>
    private (float, float) FallbackScore()
    {
        float black = 0;
        float white = 6.5f; // komi

        if (Logic != null)
        {
            for (int x = 0; x < Logic.BoardSize; x++)
            {
                for (int y = 0; y < Logic.BoardSize; y++)
                {
                    if (Logic.Board[x, y] == StoneColor.Black) black++;
                    else if (Logic.Board[x, y] == StoneColor.White) white++;
                }
            }
            black += Logic.BlackCaptures;
            white += Logic.WhiteCaptures;
        }

        return (black, white);
    }

    /// <summary>
    /// Start a new game with the specified settings.
    /// </summary>
    public void StartGame(GameMode mode, DifficultyLevel difficulty)
    {
        CurrentMode = mode;
        CurrentDifficulty = difficulty;

        int boardSize = GetBoardSize(difficulty);
        Logic = new GoLogic(boardSize);
        IsGameActive = true;
        IsAIThinking = false;

        Debug.Log($"Starting game: {mode}, {difficulty} ({boardSize}x{boardSize})");

        OnGameStarted?.Invoke();
        OnTurnChanged?.Invoke(StoneColor.Black);
    }

    /// <summary>
    /// Get board size from difficulty level.
    /// </summary>
    public int GetBoardSize(DifficultyLevel difficulty)
    {
        switch (difficulty)
        {
            case DifficultyLevel.Easy: return 9;
            case DifficultyLevel.Medium: return 13;
            case DifficultyLevel.Hard: return 19;
            default: return 9;
        }
    }

    /// <summary>
    /// Handle a click on the board at the given position.
    /// </summary>
    public void HandleBoardClick(int x, int y)
    {
        if (!IsGameActive || Logic.IsGameOver || IsAIThinking) return;

        // In AI mode, only allow clicks on the human player's turn (Black)
        if (CurrentMode == GameMode.PlayerVsAI && Logic.CurrentPlayer != StoneColor.Black)
            return;

        TryPlaceStone(x, y);
    }

    /// <summary>
    /// Attempt to place a stone at the given position.
    /// </summary>
    private bool TryPlaceStone(int x, int y)
    {
        StoneColor playerColor = Logic.CurrentPlayer;

        // Save captured stones info before the move
        StoneColor[,] boardBefore = Logic.CloneBoard();

        if (Logic.PlaceStone(x, y))
        {
            // Find captured stones
            List<BoardPosition> captured = FindCapturedStones(boardBefore, Logic.Board, Logic.BoardSize);

            OnStonePlaced?.Invoke(x, y, playerColor);

            if (captured.Count > 0)
            {
                OnStonesCaptured?.Invoke(captured);
                PlaySound("PlayCaptureSound");
            }
            else
            {
                PlaySound("PlayPlaceSound");
            }

            OnTurnChanged?.Invoke(Logic.CurrentPlayer);

            // Check if game is over
            if (Logic.IsGameOver)
            {
                EndGame();
            }
            // If AI mode and now it's AI's turn
            else if (CurrentMode == GameMode.PlayerVsAI && Logic.CurrentPlayer == StoneColor.White)
            {
                StartCoroutine(AITurnCoroutine());
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// Find which stones were captured between two board states.
    /// </summary>
    private List<BoardPosition> FindCapturedStones(StoneColor[,] before, StoneColor[,] after, int size)
    {
        List<BoardPosition> captured = new List<BoardPosition>();
        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                if (before[x, y] != StoneColor.Empty && after[x, y] == StoneColor.Empty)
                {
                    captured.Add(new BoardPosition(x, y));
                }
            }
        }
        return captured;
    }

    /// <summary>
    /// Coroutine for AI turn with a small delay to feel natural.
    /// </summary>
    private IEnumerator AITurnCoroutine()
    {
        IsAIThinking = true;

        // Small delay to make it feel like the AI is "thinking"
        yield return new WaitForSeconds(0.5f);

        if (IsGameActive && !Logic.IsGameOver)
        {
            BoardPosition? aiMove = GetAIMove();

            if (aiMove.HasValue)
            {
                TryPlaceStone(aiMove.Value.X, aiMove.Value.Y);
            }
            else
            {
                // AI passes
                PassTurn();
            }
        }

        IsAIThinking = false;
    }

    /// <summary>
    /// Current player passes their turn.
    /// </summary>
    public void PassTurn()
    {
        if (!IsGameActive || Logic.IsGameOver || IsAIThinking) return;

        Logic.Pass();
        OnTurnChanged?.Invoke(Logic.CurrentPlayer);

        if (Logic.IsGameOver)
        {
            EndGame();
        }
        else if (CurrentMode == GameMode.PlayerVsAI && Logic.CurrentPlayer == StoneColor.White)
        {
            StartCoroutine(AITurnCoroutine());
        }
    }

    /// <summary>
    /// End the game and calculate final scores.
    /// </summary>
    private void EndGame()
    {
        IsGameActive = false;

        var scores = CalculateScore();

        Debug.Log($"Game Over! Black: {scores.blackScore}, White: {scores.whiteScore}");
        PlaySound("PlayGameOverSound");

        OnGameOver?.Invoke(scores.blackScore, scores.whiteScore);
    }

    /// <summary>
    /// Restart the current game with the same settings.
    /// </summary>
    public void RestartGame()
    {
        if (Logic != null)
        {
            Logic.Reset();
            IsGameActive = true;
            IsAIThinking = false;

            OnGameReset?.Invoke();
            OnTurnChanged?.Invoke(StoneColor.Black);
        }
    }

    /// <summary>
    /// Return to the main menu.
    /// </summary>
    public void ReturnToMenu()
    {
        IsGameActive = false;
        IsAIThinking = false;
        StopAllCoroutines();

        OnGameReset?.Invoke();
    }

    /// <summary>
    /// Handle hover position update.
    /// </summary>
    public void SetHoverPosition(int x, int y)
    {
        if (x != lastHoverX || y != lastHoverY)
        {
            lastHoverX = x;
            lastHoverY = y;
            OnHoverPosition?.Invoke(x, y);
        }
    }

    /// <summary>
    /// Clear hover position.
    /// </summary>
    public void ClearHover()
    {
        if (lastHoverX != -1 || lastHoverY != -1)
        {
            lastHoverX = -1;
            lastHoverY = -1;
            OnHoverPosition?.Invoke(-1, -1);
        }
    }
}