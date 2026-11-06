namespace Server.Models;

/// <summary>
/// Сообщение чата внутри партии. Сохраняется в базе данных.
/// </summary>
public class ChatMessage
{
    public int Id { get; set; }

    public int GameId { get; set; }

    public Game? Game { get; set; }

    public string PlayerName { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
