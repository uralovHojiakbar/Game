namespace Game.Models;

public class GameMove
{
    public int Id { get; set; }

    public int GameSessionId { get; set; }
    public GameSession? GameSession { get; set; }

    public int MoveNumber { get; set; }
    public string PlayerName { get; set; } = "";
    public char Symbol { get; set; } 
    public int Cell { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
