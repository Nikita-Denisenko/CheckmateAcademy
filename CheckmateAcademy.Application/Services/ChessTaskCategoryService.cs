
using CheckmateAcademy.Application.DTOs.Requests.ChessTaskCategories;
using CheckmateAcademy.Application.DTOs.Responses.ChessTaskCategories;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Application.Services
{
    public class ChessTaskCategoryService : IChessTaskCategoryService
    {
        private readonly IChessTaskCategoryRepository _categoryRepository;
        private readonly IChessTaskRepository _taskRepository;
        private readonly IUserRepository _userRepository;
        private readonly ICurrentUserService _currentUserService;

        public ChessTaskCategoryService(
            IChessTaskCategoryRepository categoryRepository,
            IChessTaskRepository taskRepository,
            IUserRepository userRepository,
            ICurrentUserService currentUserService)
        {
            _categoryRepository = categoryRepository
                ?? throw new ArgumentNullException(nameof(categoryRepository));

            _taskRepository = taskRepository
                ?? throw new ArgumentNullException(nameof(taskRepository));

            _userRepository = userRepository
                ?? throw new ArgumentNullException(nameof(userRepository));

            _currentUserService = currentUserService
                ?? throw new ArgumentNullException(nameof(currentUserService));
        }

        public async Task<ChessTaskCategoryResponse> CreateCategoryAsync(
            CreateChessTaskCategoryRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            await EnsureAdminAccessAsync(ct);

            var category = new ChessTaskCategory(
                await _categoryRepository.GetNextIdAsync(ct),
                request.Name,
                request.Description,
                request.ImagePath);

            await _categoryRepository.CreateCategoryAsync(category, ct);

            return ToResponse(category);
        }

        public async Task UpdateCategoryAsync(
            UpdateChessTaskCategoryRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            await EnsureAdminAccessAsync(ct);

            var category = new ChessTaskCategory(
                request.Id,
                request.Name,
                request.Description,
                request.ImagePath);

            await _categoryRepository.UpdateCategoryAsync(category, ct);
        }

        public async Task DeleteCategoryAsync(
            DeleteChessTaskCategoryRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            await EnsureAdminAccessAsync(ct);

            await _categoryRepository.DeleteCategoryAsync(request.Id, ct);
        }

        public async Task<ChessTaskCategoriesResponse> GetCategoriesAsync(
            GetChessTaskCategoriesRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            var categories = await _categoryRepository.GetAllCategoriesAsync(ct);
            var tasks = await _taskRepository.GetAllChessTasksAsync(ct);

            var taskCounts = tasks
                .GroupBy(task => task.CategoryId)
                .ToDictionary(
                    group => group.Key,
                    group => group.Count());

            return new ChessTaskCategoriesResponse
            {
                Categories = categories
                    .Select(category => ToResponse(
                        category,
                        taskCounts.GetValueOrDefault(category.Id)))
                    .ToList()
            };
        }

        private async Task EnsureAdminAccessAsync(CancellationToken ct)
        {
            var userId = _currentUserService.UserId
                ?? throw new UnauthorizedAccessException("User is not authenticated.");

            var user = await _userRepository.GetUserByIdAsync(userId, ct)
                ?? throw new UnauthorizedAccessException("User not found.");

            if (user.Account.Role != Role.Admin)
                throw new UnauthorizedAccessException("Admin access required.");
        }

        private static ChessTaskCategoryResponse ToResponse(
            ChessTaskCategory category,
            int tasksCount = 0)
        {
            return new ChessTaskCategoryResponse
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                ImagePath = category.ImagePath,
                TasksCount = tasksCount
            };
        }
    }
}
