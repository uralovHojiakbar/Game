namespace Game.Models;

public class Player
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenUtc { get; set; } = DateTime.UtcNow;
}
