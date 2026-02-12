using Game.Data;
using Game.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Game.Hubs;

public class GameHub : Hub
{
    private readonly AppDbContext _db;

    public GameHub(AppDbContext db)
    {
        _db = db;
    }

    // client: connection.start -> invoke("JoinRoom", code, playerName)
    public async Task JoinRoom(string code, string playerName)
    {
        var session = await _db.GameSessions.FirstOrDefaultAsync(g => g.Code == code);
        if (session == null)
        {
            await Clients.Caller.SendAsync("Error", "Game not found.");
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, code);

        // Hamma guruhga state yuboramiz
        await Clients.Group(code).SendAsync("GameUpdated", ToDto(session));
    }

    public async Task LeaveRoom(string code)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, code);
    }

    public async Task MakeMove(string code, string playerName, int cell)
    {
        if (cell < 0 || cell > 8)
        {
            await Clients.Caller.SendAsync("Error", "Invalid cell.");
            return;
        }

        var session = await _db.GameSessions
            .Include(g => g.Moves)
            .FirstOrDefaultAsync(g => g.Code == code);

        if (session == null)
        {
            await Clients.Caller.SendAsync("Error", "Game not found.");
            return;
        }

        if (session.Status != GameStatus.InProgress)
        {
            await Clients.Caller.SendAsync("Error", "Game is not in progress.");
            return;
        }

        // Kimning navbati?
        var expectedPlayer = session.Turn == 'X' ? session.HostName : session.GuestName;
        if (expectedPlayer == null || !string.Equals(expectedPlayer, playerName, StringComparison.OrdinalIgnoreCase))
        {
            await Clients.Caller.SendAsync("Error", "Not your turn.");
            return;
        }

        // Cell bo‘shmi?
        var board = session.Board.ToCharArray();
        if (board[cell] != '-')
        {
            await Clients.Caller.SendAsync("Error", "Cell is already taken.");
            return;
        }

        // Move yozamiz
        board[cell] = session.Turn;
        session.Board = new string(board);

        var moveNumber = session.Moves.Count + 1;
        session.Moves.Add(new GameMove
        {
            GameSessionId = session.Id,
            MoveNumber = moveNumber,
            PlayerName = playerName,
            Symbol = session.Turn,
            Cell = cell
        });

        // Win/draw tekshir
        var result = Evaluate(session.Board);
        if (result != GameResult.None)
        {
            session.Result = result;
            session.Status = GameStatus.Finished;
            session.FinishedAtUtc = DateTime.UtcNow;

            await UpdateStats(session);
        }
        else
        {
            // navbat almashadi
            session.Turn = session.Turn == 'X' ? 'O' : 'X';
        }

        await _db.SaveChangesAsync();

        await Clients.Group(code).SendAsync("GameUpdated", ToDto(session));
    }

    private async Task UpdateStats(GameSession session)
    {
        if (session.GuestName == null) return;

        var host = await GetOrCreatePlayer(session.HostName);
        var guest = await GetOrCreatePlayer(session.GuestName);

        if (session.Result == GameResult.Draw)
        {
            host.Draws++; guest.Draws++;
        }
        else if (session.Result == GameResult.X_Wins)
        {
            // X = host
            host.Wins++; guest.Losses++;
        }
        else if (session.Result == GameResult.O_Wins)
        {
            host.Losses++; guest.Wins++;
        }

        host.LastSeenUtc = DateTime.UtcNow;
        guest.LastSeenUtc = DateTime.UtcNow;
    }

    private async Task<Player> GetOrCreatePlayer(string name)
    {
        var normalized = name.Trim();
        var existing = await _db.Players.FirstOrDefaultAsync(p => p.Name == normalized);
        if (existing != null) return existing;

        var pnew = new Player { Name = normalized };
        _db.Players.Add(pnew);
        await _db.SaveChangesAsync();
        return pnew;
    }

    private static GameStateDto ToDto(GameSession s) =>
        new(
            s.Code,
            s.HostName,
            s.GuestName,
            s.Board,
            s.Turn,
            s.Status.ToString(),
            s.Result.ToString()
        );

    private static GameResult Evaluate(string board)
    {
        // board length = 9
        int[][] lines = new[]
        {
            new[]{0,1,2}, new[]{3,4,5}, new[]{6,7,8},
            new[]{0,3,6}, new[]{1,4,7}, new[]{2,5,8},
            new[]{0,4,8}, new[]{2,4,6}
        };

        foreach (var line in lines)
        {
            var a = board[line[0]];
            var b = board[line[1]];
            var c = board[line[2]];
            if (a != '-' && a == b && b == c)
            {
                return a == 'X' ? GameResult.X_Wins : GameResult.O_Wins;
            }
        }

        if (!board.Contains('-'))
            return GameResult.Draw;

        return GameResult.None;
    }
}
