using CheckmateAcademy.Application.DTOs.Requests.ChessTasks;
using CheckmateAcademy.Application.DTOs.Responses.ChessTasks;

namespace CheckmateAcademy.Application.Interfaces.Services
{
    public interface IChessTaskService
    {
        Task CreateChessTaskAsync(CreateChessTaskRequest request, CancellationToken ct);
        Task UpdateChessTaskAsync(UpdateChessTaskRequest request, CancellationToken ct);
        Task DeleteChessTaskAsync(DeleteChessTaskRequest request, CancellationToken ct);
        Task<ChessTaskResponse> GetChessTaskAsync(GetChessTaskRequest request, CancellationToken ct);
        Task<ChessTasksResponse> GetChessTasksAsync(GetChessTasksRequest request, CancellationToken ct);
        Task<SolveChessTaskResponse> SolveChessTaskAsync(SolveChessTaskRequest request, CancellationToken ct);
        Task<ChessTaskResponse?> GetNextChessTaskAsync(
            GetNextChessTaskRequest request,
            CancellationToken ct);
    }
}
