using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Dtos;
using Server.Models;
using Server.Services;

namespace Server.Hubs;

/// <summary>
/// Хаб реального времени для игры в крестики-нолики.
///
/// Методы обработки сообщений от клиента:
///  • CreateGame        — создание партии;
///  • JoinGame          — подключение к партии;
///  • MakeMove          — ход;
///  • SendChatMessage   — сообщение чата.
///
/// Методы отправки сообщений клиентам:
///  • ReceiveGames       — всем клиентам (список партий);
///  • GameUpdated        — группе партии (состояние поля);
///  • GameJoined         — отправителю;
///  • ReceiveChatMessage — группе партии (чат);
///  • ReceiveError       — отправителю (ошибка).
/// </summary>
public class GameHub : Hub
{
    private readonly AppDbContext _db;
    private readonly GameRegistry _registry;

    public GameHub(AppDbContext db, GameRegistry registry)
    {
        _db = db;
        _registry = registry;
    }

    private static string GroupName(int gameId) => $"game-{gameId}";

    public override async Task OnConnectedAsync()
    {
        // Отправка списка партий конкретному подключившемуся клиенту.
        await Clients.Caller.SendAsync("ReceiveGames", await GetGameSummariesAsync());
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var affectedGames = _registry.ReleaseConnection(Context.ConnectionId);

        foreach (var gameId in affectedGames)
        {
            var game = await _db.Games.FirstOrDefaultAsync(g => g.Id == gameId);

            if (game is { Status: GameStatus.InProgress })
            {
                game.Status = GameStatus.Finished;
                game.Winner = "Abandoned";
                game.FinishedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }

            // Отправка обновлённого состояния группе партии.
            await Clients.Group(GroupName(gameId))
                         .SendAsync("GameUpdated", await BuildStateAsync(gameId));
        }

        await Clients.All.SendAsync("ReceiveGames", await GetGameSummariesAsync());
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>Метод обработки сообщений №1: создание новой партии.</summary>
    public async Task CreateGame(int boardSize, string playerName)
    {
        if (boardSize < Game.MinBoardSize || boardSize > Game.MaxBoardSize)
        {
            await SendErrorAsync($"Размер поля должен быть от {Game.MinBoardSize} до {Game.MaxBoardSize}.");
            return;
        }

        var player = NormalizeName(playerName);

        var game = new Game
        {
            BoardSize = boardSize,
            Board = Game.CreateEmptyBoard(boardSize),
            Status = GameStatus.Waiting,
            PlayerXName = player,
            CreatedAt = DateTime.UtcNow
        };

        _db.Games.Add(game);
        await _db.SaveChangesAsync();

        _registry.SeatX(game.Id, Context.ConnectionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(game.Id));

        // Отправка состояния отправителю и списка партий — всем клиентам.
        await Clients.Caller.SendAsync("YouAre", "X");
        await Clients.Caller.SendAsync("GameJoined", await BuildStateAsync(game.Id));
        await Clients.All.SendAsync("ReceiveGames", await GetGameSummariesAsync());
    }

    /// <summary>Метод обработки сообщений №2: подключение к партии.</summary>
    public async Task JoinGame(int gameId, string playerName)
    {
        var game = await _db.Games.FirstOrDefaultAsync(g => g.Id == gameId);

        if (game is null)
        {
            await SendErrorAsync($"Партия #{gameId} не найдена.");
            return;
        }

        var symbol = _registry.SymbolOf(gameId, Context.ConnectionId);

        // Свободное место игрока O занимает первый подключившийся.
        if (symbol is null
            && game.Status != GameStatus.Finished
            && game.PlayerOName is null
            && _registry.TrySeatO(gameId, Context.ConnectionId))
        {
            game.PlayerOName = NormalizeName(playerName);

            if (game.Status == GameStatus.Waiting)
            {
                game.Status = GameStatus.InProgress;
            }

            await _db.SaveChangesAsync();
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(gameId));

        // Отправка состояния отправителю и группе партии.
        await Clients.Caller.SendAsync("YouAre", _registry.SymbolOf(gameId, Context.ConnectionId));
        await Clients.Caller.SendAsync("GameJoined", await BuildStateAsync(gameId));
        await Clients.Caller.SendAsync("ReceiveChatHistory", await GetChatHistoryAsync(gameId));
        await Clients.Group(GroupName(gameId)).SendAsync("GameUpdated", await BuildStateAsync(gameId));
        await Clients.All.SendAsync("ReceiveGames", await GetGameSummariesAsync());
    }

    /// <summary>Метод обработки сообщений №3: ход в партии.</summary>
    public async Task MakeMove(int gameId, int row, int column)
    {
        // Изменения одной партии обрабатываются последовательно.
        var gate = _registry.LockFor(gameId);
        await gate.WaitAsync();

        try
        {
            var game = await _db.Games.FirstOrDefaultAsync(g => g.Id == gameId);

            if (game is null)
            {
                await SendErrorAsync($"Партия #{gameId} не найдена.");
                return;
            }

            if (game.Status != GameStatus.InProgress)
            {
                await SendErrorAsync("Партия ещё не началась или уже завершена.");
                return;
            }

            var symbol = _registry.SymbolOf(gameId, Context.ConnectionId);

            if (symbol is null)
            {
                await SendErrorAsync("Вы наблюдатель и не можете делать ходы.");
                return;
            }

            if (symbol != game.CurrentTurn)
            {
                await SendErrorAsync("Сейчас не ваш ход.");
                return;
            }

            if (!GameRules.IsCellFree(game.Board, game.BoardSize, row, column))
            {
                await SendErrorAsync("Клетка занята или находится вне поля.");
                return;
            }

            // Применяем ход к полю.
            var cells = game.Board.ToCharArray();
            cells[row * game.BoardSize + column] = symbol[0];
            game.Board = new string(cells);

            var playerName = symbol == "X" ? game.PlayerXName : game.PlayerOName;

            // Полезная нагрузка хода сохраняется в базе данных.
            _db.Moves.Add(new GameMove
            {
                GameId = game.Id,
                Symbol = symbol,
                Row = row,
                Column = column,
                PlayerName = playerName ?? "Игрок",
                CreatedAt = DateTime.UtcNow
            });

            if (GameRules.CheckWin(game.Board, game.BoardSize, row, column, symbol, Game.WinLength))
            {
                game.Status = GameStatus.Finished;
                game.Winner = symbol;
                game.FinishedAt = DateTime.UtcNow;
            }
            else if (GameRules.IsBoardFull(game.Board))
            {
                game.Status = GameStatus.Finished;
                game.Winner = "Draw";
                game.FinishedAt = DateTime.UtcNow;
            }
            else
            {
                game.CurrentTurn = game.NextTurn;
            }

            await _db.SaveChangesAsync();

            // Отправка нового состояния поля группе партии.
            await Clients.Group(GroupName(gameId))
                         .SendAsync("GameUpdated", await BuildStateAsync(gameId));

            if (game.Status == GameStatus.Finished)
            {
                await Clients.All.SendAsync("ReceiveGames", await GetGameSummariesAsync());
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Метод обработки сообщений №4: сообщение чата партии.</summary>
    public async Task SendChatMessage(int gameId, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            await SendErrorAsync("Сообщение не может быть пустым.");
            return;
        }

        var game = await _db.Games.AsNoTracking().FirstOrDefaultAsync(g => g.Id == gameId);

        if (game is null)
        {
            await SendErrorAsync($"Партия #{gameId} не найдена.");
            return;
        }

        var symbol = _registry.SymbolOf(gameId, Context.ConnectionId);
        var playerName = symbol switch
        {
            "X" => game.PlayerXName,
            "O" => game.PlayerOName,
            _ => "Наблюдатель"
        };

        // Полезная нагрузка сообщения сохраняется в базе данных.
        var message = new ChatMessage
        {
            GameId = gameId,
            PlayerName = playerName ?? "Игрок",
            Text = text.Trim().Length > 500 ? text.Trim()[..500] : text.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.ChatMessages.Add(message);
        await _db.SaveChangesAsync();

        var dto = new ChatMessageDto(message.Id, message.PlayerName, message.Text, message.CreatedAt);

        // Отправка сообщения группе партии.
        await Clients.Group(GroupName(gameId)).SendAsync("ReceiveChatMessage", dto);
    }

    // ------------------------------------------------------------------
    // Вспомогательные методы
    // ------------------------------------------------------------------
    private Task SendErrorAsync(string message) =>
        Clients.Caller.SendAsync("ReceiveError", message);

    private async Task<List<GameSummaryDto>> GetGameSummariesAsync()
    {
        var games = await _db.Games
            .AsNoTracking()
            .OrderByDescending(g => g.CreatedAt)
            .Take(30)
            .ToListAsync();

        return games
            .Select(g => new GameSummaryDto(
                g.Id,
                g.BoardSize,
                g.Status.ToString(),
                g.CurrentTurn,
                g.PlayerXName,
                g.PlayerOName,
                g.Winner,
                g.CreatedAt))
            .ToList();
    }

    private async Task<List<ChatMessageDto>> GetChatHistoryAsync(int gameId)
    {
        var messages = await _db.ChatMessages
            .AsNoTracking()
            .Where(m => m.GameId == gameId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(50)
            .ToListAsync();

        messages.Reverse();

        return messages
            .Select(m => new ChatMessageDto(m.Id, m.PlayerName, m.Text, m.CreatedAt))
            .ToList();
    }

    private async Task<GameStateDto> BuildStateAsync(int gameId)    {
        var game = await _db.Games.AsNoTracking().FirstAsync(g => g.Id == gameId);

        return new GameStateDto(
            game.Id,
            game.BoardSize,
            game.Board,
            game.CurrentTurn,
            game.Status.ToString(),
            game.Winner,
            game.PlayerXName,
            game.PlayerOName,
            game.Status == GameStatus.Finished);
    }

    private static string NormalizeName(string? name)
    {
        var trimmed = string.IsNullOrWhiteSpace(name) ? "Игрок" : name.Trim();

        return trimmed.Length > 50 ? trimmed[..50] : trimmed;
    }
}
