namespace Server.Models;

/// <summary>Состояние игровой партии.</summary>
public enum GameStatus
{
    /// <summary>Ожидание второго игрока.</summary>
    Waiting = 0,

    /// <summary>Партия идёт.</summary>
    InProgress = 1,

    /// <summary>Партия завершена.</summary>
    Finished = 2
}

/// <summary>
/// Партия в крестики-нолики с настраиваемым размером поля.
/// </summary>
public class Game
{
    public const int MinBoardSize = 3;
    public const int MaxBoardSize = 8;

    /// <summary>Длина выигрышной линии (три подряд по горизонтали, вертикали или диагонали).</summary>
    public const int WinLength = 3;

    /// <summary>Символ пустой клетки в строковом представлении поля.</summary>
    public const char EmptyCell = '.';

    public int Id { get; set; }

    /// <summary>Размер стороны поля (поле квадратное: <c>BoardSize × BoardSize</c>).</summary>
    public int BoardSize { get; set; }

    /// <summary>
    /// Поле в виде строки длиной <c>BoardSize * BoardSize</c>.
    /// Символы: <c>.</c> — пусто, <c>X</c> и <c>O</c> — ходы игроков.
    /// </summary>
    public string Board { get; set; } = string.Empty;

    /// <summary>Чей сейчас ход: <c>X</c> или <c>O</c>.</summary>
    public string CurrentTurn { get; set; } = "X";

    public GameStatus Status { get; set; } = GameStatus.Waiting;

    /// <summary>Победитель: <c>X</c>, <c>O</c>, <c>Draw</c> или <c>Abandoned</c>; null, пока игра не завершена.</summary>
    public string? Winner { get; set; }

    public string? PlayerXName { get; set; }

    public string? PlayerOName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? FinishedAt { get; set; }

    /// <summary>История ходов партии.</summary>
    public List<GameMove> Moves { get; set; } = new();

    /// <summary>Создаёт пустое поле указанного размера.</summary>
    public static string CreateEmptyBoard(int boardSize)
    {
        return new string(EmptyCell, boardSize * boardSize);
    }

    /// <summary>Символ игрока, который ходит следующим.</summary>
    public string NextTurn => CurrentTurn == "X" ? "O" : "X";
}
