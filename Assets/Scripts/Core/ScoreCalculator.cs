using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Calculates the score of a Go game using Chinese rules (area scoring).
/// Territory = empty intersections surrounded by one color.
/// Score = Territory + Stones on board + Komi (for white).
/// </summary>
public class ScoreCalculator : MonoBehaviour
{
    public static ScoreCalculator Instance { get; private set; }

    // Komi: compensation points for white (playing second)
    public float Komi { get; set; } = 6.5f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// Calculate final scores for both players.
    /// Returns (blackScore, whiteScore).
    /// </summary>
    public (float blackScore, float whiteScore) CalculateScore(GoLogic logic)
    {
        int boardSize = logic.BoardSize;
        bool[,] visited = new bool[boardSize, boardSize];
        
        float blackTerritory = 0;
        float whiteTerritory = 0;
        int blackStones = 0;
        int whiteStones = 0;

        // Count stones on board
        for (int x = 0; x < boardSize; x++)
        {
            for (int y = 0; y < boardSize; y++)
            {
                if (logic.Board[x, y] == StoneColor.Black) blackStones++;
                else if (logic.Board[x, y] == StoneColor.White) whiteStones++;
            }
        }

        // Find territory (empty regions completely surrounded by one color)
        for (int x = 0; x < boardSize; x++)
        {
            for (int y = 0; y < boardSize; y++)
            {
                if (!visited[x, y] && logic.Board[x, y] == StoneColor.Empty)
                {
                    // Flood fill to find this empty region
                    HashSet<BoardPosition> region = new HashSet<BoardPosition>();
                    bool touchesBlack = false;
                    bool touchesWhite = false;
                    
                    FloodFillEmpty(logic, x, y, visited, region, ref touchesBlack, ref touchesWhite);

                    // Territory belongs to a color only if it touches only that color
                    if (touchesBlack && !touchesWhite)
                        blackTerritory += region.Count;
                    else if (touchesWhite && !touchesBlack)
                        whiteTerritory += region.Count;
                    // If touches both or neither, it's neutral (dame)
                }
            }
        }

        // Chinese scoring: stones + territory + komi for white
        float blackScore = blackStones + blackTerritory;
        float whiteScore = whiteStones + whiteTerritory + Komi;

        return (blackScore, whiteScore);
    }

    /// <summary>
    /// Flood fill to find a connected empty region and what colors border it.
    /// </summary>
    private void FloodFillEmpty(GoLogic logic, int startX, int startY, bool[,] visited,
        HashSet<BoardPosition> region, ref bool touchesBlack, ref bool touchesWhite)
    {
        Queue<BoardPosition> queue = new Queue<BoardPosition>();
        BoardPosition start = new BoardPosition(startX, startY);
        queue.Enqueue(start);
        visited[startX, startY] = true;
        region.Add(start);

        while (queue.Count > 0)
        {
            BoardPosition current = queue.Dequeue();
            
            foreach (BoardPosition neighbor in logic.GetNeighbors(current))
            {
                StoneColor color = logic.Board[neighbor.X, neighbor.Y];
                
                if (color == StoneColor.Black) touchesBlack = true;
                else if (color == StoneColor.White) touchesWhite = true;
                else if (!visited[neighbor.X, neighbor.Y])
                {
                    visited[neighbor.X, neighbor.Y] = true;
                    region.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
        }
    }

    /// <summary>
    /// Get territory map showing which player controls each empty intersection.
    /// 0 = neutral, 1 = black territory, 2 = white territory
    /// </summary>
    public int[,] GetTerritoryMap(GoLogic logic)
    {
        int boardSize = logic.BoardSize;
        int[,] territoryMap = new int[boardSize, boardSize];
        bool[,] visited = new bool[boardSize, boardSize];

        for (int x = 0; x < boardSize; x++)
        {
            for (int y = 0; y < boardSize; y++)
            {
                if (!visited[x, y] && logic.Board[x, y] == StoneColor.Empty)
                {
                    HashSet<BoardPosition> region = new HashSet<BoardPosition>();
                    bool touchesBlack = false;
                    bool touchesWhite = false;
                    
                    FloodFillEmpty(logic, x, y, visited, region, ref touchesBlack, ref touchesWhite);

                    int owner = 0;
                    if (touchesBlack && !touchesWhite) owner = 1;
                    else if (touchesWhite && !touchesBlack) owner = 2;

                    foreach (BoardPosition pos in region)
                    {
                        territoryMap[pos.X, pos.Y] = owner;
                    }
                }
            }
        }

        return territoryMap;
    }
}