namespace Game.Models;

public enum GameStatus
{
    Waiting = 0,
    InProgress = 1,
    Finished = 2
}

public enum GameResult
{
    None = 0,
    X_Wins = 1,
    O_Wins = 2,
    Draw = 3
}

public class GameSession
{
    public int Id { get; set; }

    // Lobbyda chiroyli ko‘rinsin deb, join code
    public string Code { get; set; } = "";

    public string HostName { get; set; } = "";
    public string? GuestName { get; set; }

    // X = host, O = guest
    public string Board { get; set; } = "---------"; // 9 char: X/O/-

    public char Turn { get; set; } = 'X'; // X starts

    public GameStatus Status { get; set; } = GameStatus.Waiting;
    public GameResult Result { get; set; } = GameResult.None;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }

    public List<GameMove> Moves { get; set; } = new();
}
