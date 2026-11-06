namespace Server.Dtos;

/// <summary>Краткая информация о партии для списка игр.</summary>
public record GameSummaryDto(
    int Id,
    int BoardSize,
    string Status,
    string CurrentTurn,
    string? PlayerXName,
    string? PlayerOName,
    string? Winner,
    DateTime CreatedAt);

/// <summary>Полное состояние партии, отправляемое клиентам.</summary>
public record GameStateDto(
    int Id,
    int BoardSize,
    string Board,
    string CurrentTurn,
    string Status,
    string? Winner,
    string? PlayerXName,
    string? PlayerOName,
    bool IsFinished);

/// <summary>Сообщение чата внутри партии.</summary>
public record ChatMessageDto(
    int Id,
    string PlayerName,
    string Text,
    DateTime CreatedAt);
