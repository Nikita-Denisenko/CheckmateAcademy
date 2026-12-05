
using CheckmateAcademy.Domain.Entities;

namespace CheckmateAcademy.Application.Interfaces.Repositories
{
    public interface IGameRepository
    {
        Task CreateGameAsync(Game game, CancellationToken ct);
        Task<Game?> GetGameByIdAsync(int id, CancellationToken ct);
        Task<Game?> GetUnfinishedGameByUserAndBotAsync(
            int userId,
            int botId,
            CancellationToken ct);
        Task<List<Game>> GetAllGamesAsync(CancellationToken ct);
        Task UpdateGameAsync(Game game, CancellationToken ct);
        Task DeleteGameAsync(int id, CancellationToken ct);
        Task<int> GetNextIdAsync(CancellationToken ct);
    }
}

