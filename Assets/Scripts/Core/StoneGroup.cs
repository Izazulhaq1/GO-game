using System.Collections.Generic;

/// <summary>
/// Represents a connected group of stones on the board.
/// Used for territory calculation and capture detection.
/// </summary>
public class StoneGroup
{
    /// <summary>
    /// Color of the stones in this group.
    /// </summary>
    public StoneColor Color { get; private set; }

    /// <summary>
    /// All positions occupied by this group.
    /// </summary>
    public HashSet<BoardPosition> Stones { get; private set; }

    /// <summary>
    /// All liberty positions of this group.
    /// </summary>
    public HashSet<BoardPosition> Liberties { get; private set; }

    public StoneGroup(StoneColor color)
    {
        Color = color;
        Stones = new HashSet<BoardPosition>();
        Liberties = new HashSet<BoardPosition>();
    }

    /// <summary>
    /// Number of stones in this group.
    /// </summary>
    public int Size => Stones.Count;

    /// <summary>
    /// Number of liberties this group has.
    /// </summary>
    public int LibertyCount => Liberties.Count;

    /// <summary>
    /// Whether this group is in atari (only 1 liberty remaining).
    /// </summary>
    public bool IsInAtari => LibertyCount == 1;

    /// <summary>
    /// Whether this group is captured (0 liberties).
    /// </summary>
    public bool IsCaptured => LibertyCount == 0;
}