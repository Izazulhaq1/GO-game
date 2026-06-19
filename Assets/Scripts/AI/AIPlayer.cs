using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AI opponent for Go.
/// Uses a heuristic-based approach combining:
/// - Capture opportunities (prioritize capturing opponent groups)
/// - Avoid self-atari (don't put own groups in danger)
/// - Influence/territory (prefer moves that extend influence)
/// - Pattern matching (basic eye and connection patterns)
/// - Random exploration with weights
/// </summary>
public class AIPlayer : MonoBehaviour
{
    public static AIPlayer Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// Get the best move for the current game state.
    /// Returns null if the AI decides to pass.
    /// </summary>
    public BoardPosition? GetMove(GoLogic logic)
    {
        List<BoardPosition> validMoves = logic.GetValidMoves(logic.CurrentPlayer);
        
        if (validMoves.Count == 0)
            return null;

        // Score each valid move
        List<(BoardPosition pos, float score)> scoredMoves = new List<(BoardPosition, float)>();
        
        foreach (BoardPosition move in validMoves)
        {
            float score = EvaluateMove(logic, move);
            scoredMoves.Add((move, score));
        }

        // Sort by score descending
        scoredMoves.Sort((a, b) => b.score.CompareTo(a.score));

        // If the best move has a very low score, consider passing
        if (scoredMoves[0].score < -10f)
            return null;

        // Add some randomness: pick from top moves with weighted probability
        int topCount = Mathf.Min(3, scoredMoves.Count);
        float totalWeight = 0f;
        
        for (int i = 0; i < topCount; i++)
        {
            float weight = Mathf.Max(0.1f, scoredMoves[i].score + 100f); // Offset to avoid negatives
            totalWeight += weight;
        }

        float rand = Random.Range(0f, totalWeight);
        float cumulative = 0f;
        
        for (int i = 0; i < topCount; i++)
        {
            float weight = Mathf.Max(0.1f, scoredMoves[i].score + 100f);
            cumulative += weight;
            if (rand <= cumulative)
                return scoredMoves[i].pos;
        }

        return scoredMoves[0].pos;
    }

    /// <summary>
    /// Evaluate a potential move and return a heuristic score.
    /// Higher score = better move.
    /// </summary>
    private float EvaluateMove(GoLogic logic, BoardPosition move)
    {
        float score = 0f;
        StoneColor aiColor = logic.CurrentPlayer;
        StoneColor opponent = GoLogic.GetOpponent(aiColor);
        int boardSize = logic.BoardSize;

        // Temporarily place the stone
        StoneColor[,] boardBackup = logic.CloneBoard();
        logic.Board[move.X, move.Y] = aiColor;

        // 1. CAPTURE SCORE: Check if this move captures opponent stones
        int captureCount = 0;
        foreach (BoardPosition neighbor in logic.GetNeighbors(move))
        {
            if (logic.Board[neighbor.X, neighbor.Y] == opponent)
            {
                HashSet<BoardPosition> group = logic.GetGroup(neighbor);
                if (logic.CountLiberties(group) == 0)
                {
                    captureCount += group.Count;
                }
            }
        }
        score += captureCount * 20f;

        // 2. ATARI SCORE: Check if this move puts opponent groups in atari
        foreach (BoardPosition neighbor in logic.GetNeighbors(move))
        {
            if (logic.Board[neighbor.X, neighbor.Y] == opponent)
            {
                HashSet<BoardPosition> group = logic.GetGroup(neighbor);
                int liberties = logic.CountLiberties(group);
                if (liberties == 1) score += group.Count * 5f; // Atari!
                else if (liberties == 2) score += group.Count * 2f;
            }
        }

        // 3. SELF-DEFENSE: Check if this move saves own groups that are in danger
        HashSet<BoardPosition> ownGroup = logic.GetGroup(move);
        int ownLiberties = logic.CountLiberties(ownGroup);
        
        // Penalty for self-atari (putting own stones in danger)
        if (ownLiberties == 1 && captureCount == 0)
            score -= 15f;
        else if (ownLiberties == 2)
            score -= 3f;

        // Check if any friendly neighbor was in atari before this move
        logic.Board[move.X, move.Y] = StoneColor.Empty; // Temporarily remove to check
        foreach (BoardPosition neighbor in logic.GetNeighbors(move))
        {
            if (boardBackup[neighbor.X, neighbor.Y] == aiColor)
            {
                logic.Board[move.X, move.Y] = StoneColor.Empty;
                HashSet<BoardPosition> friendGroup = logic.GetGroup(neighbor);
                if (logic.CountLiberties(friendGroup) == 1)
                {
                    score += 12f; // Saving a group in atari
                }
            }
        }
        logic.Board[move.X, move.Y] = aiColor;

        // 4. CONNECTION SCORE: Connecting to friendly stones
        int friendlyNeighbors = 0;
        foreach (BoardPosition neighbor in logic.GetNeighbors(move))
        {
            if (logic.Board[neighbor.X, neighbor.Y] == aiColor)
                friendlyNeighbors++;
        }
        score += friendlyNeighbors * 1.5f;

        // 5. POSITION SCORE: Prefer certain board positions
        score += PositionalScore(move, boardSize);

        // 6. INFLUENCE: Empty neighbors mean more influence
        int emptyNeighbors = 0;
        foreach (BoardPosition neighbor in logic.GetNeighbors(move))
        {
            if (logic.Board[neighbor.X, neighbor.Y] == StoneColor.Empty)
                emptyNeighbors++;
        }
        score += emptyNeighbors * 0.5f;

        // Restore board
        for (int x = 0; x < boardSize; x++)
            for (int y = 0; y < boardSize; y++)
                logic.Board[x, y] = boardBackup[x, y];

        // 7. Small random factor for variety
        score += Random.Range(0f, 2f);

        return score;
    }

    /// <summary>
    /// Score based on board position. 
    /// Heuristic: star points and center are good. 
    /// First/second line is generally bad in the opening.
    /// </summary>
    private float PositionalScore(BoardPosition pos, int boardSize)
    {
        float score = 0f;
        
        // Distance from edge
        int distFromEdge = Mathf.Min(
            Mathf.Min(pos.X, boardSize - 1 - pos.X),
            Mathf.Min(pos.Y, boardSize - 1 - pos.Y)
        );

        // First line (edge) is usually bad
        if (distFromEdge == 0) score -= 5f;
        // Second line is usually bad
        else if (distFromEdge == 1) score -= 2f;
        // Third and fourth lines are good
        else if (distFromEdge == 2) score += 2f;
        else if (distFromEdge == 3) score += 3f;
        // Center gets a small bonus
        else score += 1f;

        // Star points get bonus (traditional strong points)
        if (IsStarPoint(pos, boardSize))
            score += 4f;

        return score;
    }

    /// <summary>
    /// Check if a position is a traditional star point (hoshi).
    /// </summary>
    private bool IsStarPoint(BoardPosition pos, int boardSize)
    {
        List<int> starCoords = new List<int>();
        
        if (boardSize == 9)
        {
            starCoords.AddRange(new[] { 2, 4, 6 });
        }
        else if (boardSize == 13)
        {
            starCoords.AddRange(new[] { 3, 6, 9 });
        }
        else if (boardSize == 19)
        {
            starCoords.AddRange(new[] { 3, 9, 15 });
        }

        return starCoords.Contains(pos.X) && starCoords.Contains(pos.Y);
    }
}