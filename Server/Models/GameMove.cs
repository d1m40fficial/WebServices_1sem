namespace Server.Models;

/// <summary>
/// Один ход в партии. Полезная нагрузка каждого хода сохраняется в базе данных.
/// </summary>
public class GameMove
{
    public int Id { get; set; }

    public int GameId { get; set; }

    public Game? Game { get; set; }

    /// <summary>Символ, которым сделан ход: <c>X</c> или <c>O</c>.</summary>
    public string Symbol { get; set; } = "X";

    public int Row { get; set; }

    public int Column { get; set; }

    public string PlayerName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
