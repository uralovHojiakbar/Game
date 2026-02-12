namespace Game.Models;

public record SetNameRequest(string Name);
public record CreateSessionResponse(string Code);
public record JoinSessionRequest(string Code);

public record LobbySessionDto(
    string Code,
    string HostName,
    string? GuestName,
    string Status,
    DateTime CreatedAtUtc
);

public record GameStateDto(
    string Code,
    string HostName,
    string? GuestName,
    string Board,
    char Turn,
    string Status,
    string Result
);

public record MakeMoveRequest(string Code, int Cell);
