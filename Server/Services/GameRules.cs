using Server.Models;

namespace Server.Services;

/// <summary>
/// Правила крестиков-ноликов: проверка корректности хода и определение победы.
/// </summary>
public static class GameRules
{
    private static readonly (int RowStep, int ColumnStep)[] Directions =
    {
        (0, 1),   // горизонталь
        (1, 0),   // вертикаль
        (1, 1),   // диагональ ↘
        (1, -1)   // диагональ ↙
    };

    /// <summary>Проверяет, что координаты в пределах поля и клетка пуста.</summary>
    public static bool IsCellFree(string board, int boardSize, int row, int column)
    {
        if (row < 0 || column < 0 || row >= boardSize || column >= boardSize)
        {
            return false;
        }

        return board[row * boardSize + column] == Game.EmptyCell;
    }

    /// <summary>Проверяет, образовал ли последний ход выигрышную линию.</summary>
    public static bool CheckWin(string board, int boardSize, int row, int column, string symbol, int winLength)
    {
        foreach (var (rowStep, columnStep) in Directions)
        {
            var count = 1
                        + CountDirection(board, boardSize, row, column, rowStep, columnStep, symbol)
                        + CountDirection(board, boardSize, row, column, -rowStep, -columnStep, symbol);

            if (count >= winLength)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Проверяет, что свободных клеток не осталось.</summary>
    public static bool IsBoardFull(string board) => !board.Contains(Game.EmptyCell);

    private static int CountDirection(
        string board,
        int boardSize,
        int row,
        int column,
        int rowStep,
        int columnStep,
        string symbol)
    {
        var count = 0;
        var r = row + rowStep;
        var c = column + columnStep;

        while (r >= 0 && c >= 0 && r < boardSize && c < boardSize
               && board[r * boardSize + c].ToString() == symbol)
        {
            count++;
            r += rowStep;
            c += columnStep;
        }

        return count;
    }
}
