using CheckmateAcademy.Domain.Entities;

namespace CheckmateAcademy.Application.Interfaces.Repositories
{
    public interface IChessTaskCategoryRepository
    {
        Task CreateCategoryAsync(ChessTaskCategory category, CancellationToken ct);
        Task DeleteCategoryAsync(int id, CancellationToken ct);
        Task<List<ChessTaskCategory>> GetAllCategoriesAsync(CancellationToken ct);
        Task<ChessTaskCategory?> GetCategoryByIdAsync(int id, CancellationToken ct);
        Task UpdateCategoryAsync(ChessTaskCategory category, CancellationToken ct);
        Task<int> GetNextIdAsync(CancellationToken ct);
    }
}
