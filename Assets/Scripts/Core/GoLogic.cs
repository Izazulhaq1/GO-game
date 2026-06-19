using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Represents the state of a board intersection.
/// </summary>
public enum StoneColor
{
    Empty = 0,
    Black = 1,
    White = 2
}

/// <summary>
/// Represents a position on the Go board.
/// </summary>
public struct BoardPosition
{
    public int X;
    public int Y;

    public BoardPosition(int x, int y)
    {
        X = x;
        Y = y;
    }

    public override bool Equals(object obj)
    {
        if (obj is BoardPosition other)
            return X == other.X && Y == other.Y;
        return false;
    }

    public override int GetHashCode()
    {
        return X * 100 + Y;
    }

    public static bool operator ==(BoardPosition a, BoardPosition b)
    {
        return a.X == b.X && a.Y == b.Y;
    }

    public static bool operator !=(BoardPosition a, BoardPosition b)
    {
        return !(a == b);
    }

    public override string ToString()
    {
        return $"({X}, {Y})";
    }
}

/// <summary>
/// Core Go game logic engine.
/// Handles all rules: stone placement, capturing, ko rule, liberties, and game state.
/// This class is independent of Unity rendering - pure game logic.
/// </summary>
public class GoLogic
{
    // Board state
    public int BoardSize { get; private set; }
    public StoneColor[,] Board { get; private set; }
    public StoneColor CurrentPlayer { get; private set; }
    
    // Capture counts
    public int BlackCaptures { get; private set; }
    public int WhiteCaptures { get; private set; }
    
    // Ko rule tracking
    private BoardPosition? koPosition;
    
    // Previous board state for ko detection
    private StoneColor[,] previousBoard;
    
    // Pass tracking
    public int ConsecutivePasses { get; private set; }
    public bool IsGameOver { get; private set; }
    
    // Move history
    public List<(BoardPosition pos, StoneColor color, bool isPass)> MoveHistory { get; private set; }

    /// <summary>
    /// Initialize a new Go game with the specified board size.
    /// </summary>
    /// <param name="size">Board size (9, 13, or 19)</param>
    public GoLogic(int size)
    {
        BoardSize = size;
        Board = new StoneColor[size, size];
        previousBoard = new StoneColor[size, size];
        CurrentPlayer = StoneColor.Black; // Black always goes first
        BlackCaptures = 0;
        WhiteCaptures = 0;
        ConsecutivePasses = 0;
        IsGameOver = false;
        koPosition = null;
        MoveHistory = new List<(BoardPosition, StoneColor, bool)>();
    }

    /// <summary>
    /// Attempt to place a stone at the given position.
    /// Returns true if the move is valid and was made.
    /// </summary>
    public bool PlaceStone(int x, int y)
    {
        if (IsGameOver) return false;
        
        BoardPosition pos = new BoardPosition(x, y);
        
        if (!IsValidMove(pos, CurrentPlayer))
            return false;

        // Save previous board state for ko detection
        CopyBoard(Board, previousBoard);

        // Place the stone
        Board[x, y] = CurrentPlayer;

        // Capture opponent stones
        StoneColor opponent = GetOpponent(CurrentPlayer);
        List<BoardPosition> captured = new List<BoardPosition>();
        
        // Check all four neighbors for opponent groups with no liberties
        foreach (BoardPosition neighbor in GetNeighbors(pos))
        {
            if (Board[neighbor.X, neighbor.Y] == opponent)
            {
                HashSet<BoardPosition> group = GetGroup(neighbor);
                if (CountLiberties(group) == 0)
                {
                    captured.AddRange(group);
                    RemoveGroup(group);
                }
            }
        }

        // Update capture counts
        if (CurrentPlayer == StoneColor.Black)
            BlackCaptures += captured.Count;
        else
            WhiteCaptures += captured.Count;

        // Update ko position
        if (captured.Count == 1 && GetGroup(pos).Count == 1 && CountLiberties(GetGroup(pos)) == 1)
        {
            koPosition = captured[0];
        }
        else
        {
            koPosition = null;
        }

        // Record move
        MoveHistory.Add((pos, CurrentPlayer, false));
        ConsecutivePasses = 0;

        // Switch player
        CurrentPlayer = opponent;

        return true;
    }

    /// <summary>
    /// Current player passes their turn.
    /// Two consecutive passes end the game.
    /// </summary>
    public void Pass()
    {
        if (IsGameOver) return;

        MoveHistory.Add((new BoardPosition(-1, -1), CurrentPlayer, true));
        ConsecutivePasses++;
        koPosition = null;

        if (ConsecutivePasses >= 2)
        {
            IsGameOver = true;
        }

        CurrentPlayer = GetOpponent(CurrentPlayer);
    }

    /// <summary>
    /// Check if placing a stone at the given position is a valid move.
    /// </summary>
    public bool IsValidMove(BoardPosition pos, StoneColor color)
    {
        // Check bounds
        if (pos.X < 0 || pos.X >= BoardSize || pos.Y < 0 || pos.Y >= BoardSize)
            return false;

        // Check if position is occupied
        if (Board[pos.X, pos.Y] != StoneColor.Empty)
            return false;

        // Check ko rule
        if (koPosition.HasValue && pos == koPosition.Value)
            return false;

        // Temporarily place stone to check for suicide
        Board[pos.X, pos.Y] = color;
        
        // Check if this move captures any opponent stones
        StoneColor opponent = GetOpponent(color);
        bool capturesOpponent = false;
        foreach (BoardPosition neighbor in GetNeighbors(pos))
        {
            if (Board[neighbor.X, neighbor.Y] == opponent)
            {
                HashSet<BoardPosition> group = GetGroup(neighbor);
                if (CountLiberties(group) == 0)
                {
                    capturesOpponent = true;
                    break;
                }
            }
        }

        // Check if the placed stone's group has liberties
        HashSet<BoardPosition> ownGroup = GetGroup(pos);
        int ownLiberties = CountLiberties(ownGroup);

        // Remove the temporary stone
        Board[pos.X, pos.Y] = StoneColor.Empty;

        // Suicide rule: move is invalid if it results in self-capture without capturing opponent
        if (ownLiberties == 0 && !capturesOpponent)
            return false;

        return true;
    }

    /// <summary>
    /// Get all valid moves for the specified color.
    /// </summary>
    public List<BoardPosition> GetValidMoves(StoneColor color)
    {
        List<BoardPosition> validMoves = new List<BoardPosition>();
        for (int x = 0; x < BoardSize; x++)
        {
            for (int y = 0; y < BoardSize; y++)
            {
                BoardPosition pos = new BoardPosition(x, y);
                if (IsValidMove(pos, color))
                    validMoves.Add(pos);
            }
        }
        return validMoves;
    }

    /// <summary>
    /// Get the connected group of stones that includes the given position.
    /// Uses flood-fill algorithm.
    /// </summary>
    public HashSet<BoardPosition> GetGroup(BoardPosition pos)
    {
        HashSet<BoardPosition> group = new HashSet<BoardPosition>();
        StoneColor color = Board[pos.X, pos.Y];
        
        if (color == StoneColor.Empty) return group;

        Queue<BoardPosition> queue = new Queue<BoardPosition>();
        queue.Enqueue(pos);
        group.Add(pos);

        while (queue.Count > 0)
        {
            BoardPosition current = queue.Dequeue();
            foreach (BoardPosition neighbor in GetNeighbors(current))
            {
                if (Board[neighbor.X, neighbor.Y] == color && !group.Contains(neighbor))
                {
                    group.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
        }

        return group;
    }

    /// <summary>
    /// Count the number of liberties (empty adjacent intersections) for a group.
    /// </summary>
    public int CountLiberties(HashSet<BoardPosition> group)
    {
        HashSet<BoardPosition> liberties = new HashSet<BoardPosition>();
        
        foreach (BoardPosition pos in group)
        {
            foreach (BoardPosition neighbor in GetNeighbors(pos))
            {
                if (Board[neighbor.X, neighbor.Y] == StoneColor.Empty)
                {
                    liberties.Add(neighbor);
                }
            }
        }

        return liberties.Count;
    }

    /// <summary>
    /// Get the adjacent positions (up, down, left, right) within board bounds.
    /// </summary>
    public List<BoardPosition> GetNeighbors(BoardPosition pos)
    {
        List<BoardPosition> neighbors = new List<BoardPosition>();
        
        if (pos.X > 0) neighbors.Add(new BoardPosition(pos.X - 1, pos.Y));
        if (pos.X < BoardSize - 1) neighbors.Add(new BoardPosition(pos.X + 1, pos.Y));
        if (pos.Y > 0) neighbors.Add(new BoardPosition(pos.X, pos.Y - 1));
        if (pos.Y < BoardSize - 1) neighbors.Add(new BoardPosition(pos.X, pos.Y + 1));

        return neighbors;
    }

    /// <summary>
    /// Remove all stones in a group from the board (capture).
    /// </summary>
    private void RemoveGroup(HashSet<BoardPosition> group)
    {
        foreach (BoardPosition pos in group)
        {
            Board[pos.X, pos.Y] = StoneColor.Empty;
        }
    }

    /// <summary>
    /// Get the opposite stone color.
    /// </summary>
    public static StoneColor GetOpponent(StoneColor color)
    {
        return color == StoneColor.Black ? StoneColor.White : StoneColor.Black;
    }

    /// <summary>
    /// Copy board state from source to destination.
    /// </summary>
    private void CopyBoard(StoneColor[,] source, StoneColor[,] dest)
    {
        for (int x = 0; x < BoardSize; x++)
            for (int y = 0; y < BoardSize; y++)
                dest[x, y] = source[x, y];
    }

    /// <summary>
    /// Create a deep copy of the current board state.
    /// </summary>
    public StoneColor[,] CloneBoard()
    {
        StoneColor[,] clone = new StoneColor[BoardSize, BoardSize];
        CopyBoard(Board, clone);
        return clone;
    }

    /// <summary>
    /// Reset the game to initial state.
    /// </summary>
    public void Reset()
    {
        Board = new StoneColor[BoardSize, BoardSize];
        previousBoard = new StoneColor[BoardSize, BoardSize];
        CurrentPlayer = StoneColor.Black;
        BlackCaptures = 0;
        WhiteCaptures = 0;
        ConsecutivePasses = 0;
        IsGameOver = false;
        koPosition = null;
        MoveHistory.Clear();
    }
}