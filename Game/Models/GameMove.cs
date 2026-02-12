namespace Game.Models;

public class GameMove
{
    public int Id { get; set; }

    public int GameSessionId { get; set; }
    public GameSession? GameSession { get; set; }

    public int MoveNumber { get; set; } // 1..n
    public string PlayerName { get; set; } = "";
    public char Symbol { get; set; } // X or O
    public int Cell { get; set; } // 0..8

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
