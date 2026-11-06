namespace Server.Services;

/// <summary>
/// Хранит в памяти привязку игроков к подключениям SignalR.
/// Полезная нагрузка партии хранится в базе данных, здесь — только сессии,
/// которые живут столько же, сколько соединение.
/// </summary>
public class GameRegistry
{
    private readonly object _sync = new();
    private readonly Dictionary<int, Seats> _seats = new();
    private readonly Dictionary<int, SemaphoreSlim> _locks = new();

    /// <summary>Занять место игрока X в новой партии.</summary>
    public void SeatX(int gameId, string connectionId)
    {
        lock (_sync)
        {
            GetSeats(gameId).X = connectionId;
        }
    }

    /// <summary>Попытаться занять место игрока O. Возвращает false, если место занято.</summary>
    public bool TrySeatO(int gameId, string connectionId)
    {
        lock (_sync)
        {
            var seats = GetSeats(gameId);

            if (seats.O is not null)
            {
                return false;
            }

            seats.O = connectionId;
            return true;
        }
    }

    /// <summary>Символ игрока (X или O) для указанного подключения, либо null для зрителя.</summary>
    public string? SymbolOf(int gameId, string connectionId)
    {
        lock (_sync)
        {
            if (!_seats.TryGetValue(gameId, out var seats))
            {
                return null;
            }

            if (seats.X == connectionId)
            {
                return "X";
            }

            return seats.O == connectionId ? "O" : null;
        }
    }

    /// <summary>Освобождает места во всех партиях и возвращает их идентификаторы.</summary>
    public List<int> ReleaseConnection(string connectionId)
    {
        lock (_sync)
        {
            var affected = new List<int>();

            foreach (var (gameId, seats) in _seats)
            {
                var changed = false;

                if (seats.X == connectionId)
                {
                    seats.X = null;
                    changed = true;
                }

                if (seats.O == connectionId)
                {
                    seats.O = null;
                    changed = true;
                }

                if (changed)
                {
                    affected.Add(gameId);
                }
            }

            return affected;
        }
    }

    /// <summary>
    /// Семафор для последовательной обработки изменений конкретной партии,
    /// чтобы два одновременных хода не привели к противоречивому состоянию.
    /// </summary>
    public SemaphoreSlim LockFor(int gameId)
    {
        lock (_sync)
        {
            if (!_locks.TryGetValue(gameId, out var gate))
            {
                gate = new SemaphoreSlim(1, 1);
                _locks[gameId] = gate;
            }

            return gate;
        }
    }

    private Seats GetSeats(int gameId)
    {
        if (!_seats.TryGetValue(gameId, out var seats))
        {
            seats = new Seats();
            _seats[gameId] = seats;
        }

        return seats;
    }

    private sealed class Seats
    {
        public string? X { get; set; }

        public string? O { get; set; }
    }
}
