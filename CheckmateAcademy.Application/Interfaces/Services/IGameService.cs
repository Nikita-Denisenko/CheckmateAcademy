
using CheckmateAcademy.Application.DTOs.Requests.Games;
using CheckmateAcademy.Application.DTOs.Responses.Games;

namespace CheckmateAcademy.Application.Interfaces.Services
{
    public interface IGameService
    {
        Task<GameResponse> StartGameAsync(
            StartGameRequest request,
            CancellationToken ct = default);

        Task<bool> HasUnfinishedGameAsync(
            int botId,
            CancellationToken ct = default);

        Task<GameResponse> MakeMoveAsync(
            MakeGameMoveRequest request,
            CancellationToken ct = default);

        Task<GameResponse> MakeBotMoveAsync(
            int gameId,
            CancellationToken ct = default);

        Task<GameResponse> ResignGameAsync(
            int gameId,
            CancellationToken ct = default);

        Task<GameResponse?> GetGameAsync(
            GetGameRequest request,
            CancellationToken ct = default);

        Task<List<GameResponse>> GetAllGamesAsync(
            GetAllGameRequest request,
            CancellationToken ct = default);

        Task DeleteGameAsync(
            int id,
            CancellationToken ct = default);
    }
}
