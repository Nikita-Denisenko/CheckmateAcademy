using CheckmateAcademy.Application.DTOs.Requests.ChessTaskCategories;
using CheckmateAcademy.Application.DTOs.Responses.ChessTaskCategories;

namespace CheckmateAcademy.Application.Interfaces.Services
{
    public interface IChessTaskCategoryService
    {
        Task<ChessTaskCategoryResponse> CreateCategoryAsync(
            CreateChessTaskCategoryRequest request,
            CancellationToken ct);

        Task UpdateCategoryAsync(
            UpdateChessTaskCategoryRequest request,
            CancellationToken ct);

        Task DeleteCategoryAsync(
            DeleteChessTaskCategoryRequest request,
            CancellationToken ct);

        Task<ChessTaskCategoriesResponse> GetCategoriesAsync(
            GetChessTaskCategoriesRequest request,
            CancellationToken ct);
    }
}
