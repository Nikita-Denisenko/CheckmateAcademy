using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Infrastructure.Configuration;
using CheckmateAcademy.Infrastructure.Mappers;
using System.Text.Json;

namespace CheckmateAcademy.Infrastructure.Repositories
{
    public class ChessTaskCategoryRepository : IChessTaskCategoryRepository
    {
        private readonly StorageOptions _storageOptions;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true
        };

        public ChessTaskCategoryRepository(StorageOptions storageOptions)
        {
            _storageOptions = storageOptions
                ?? throw new ArgumentNullException(nameof(storageOptions));
        }

        public async Task CreateCategoryAsync(
            ChessTaskCategory category,
            CancellationToken ct)
        {
            var categories = await GetAllCategoriesAsync(ct);

            if (categories.Any(c => c.Id == category.Id))
                throw new InvalidOperationException("Category already exists");

            categories.Add(category);

            await WriteCategoriesAsync(categories, ct);
        }

        public async Task DeleteCategoryAsync(int id, CancellationToken ct)
        {
            var categories = await GetAllCategoriesAsync(ct);

            var category = categories.FirstOrDefault(c => c.Id == id)
                ?? throw new InvalidOperationException("Category not found");

            categories.Remove(category);

            await WriteCategoriesAsync(categories, ct);
        }

        public async Task<List<ChessTaskCategory>> GetAllCategoriesAsync(
            CancellationToken ct)
        {
            EnsureFileExists();

            var json = await File.ReadAllTextAsync(
                _storageOptions.ChessTaskCategoriesFilePath,
                ct);

            var categoriesData = JsonSerializer.Deserialize<List<ChessTaskCategoryData>>(
                json,
                JsonOptions) ?? [];

            return categoriesData
                .Select(ChessTaskCategoryMapper.ToDomain)
                .ToList();
        }

        public async Task<ChessTaskCategory?> GetCategoryByIdAsync(
            int id,
            CancellationToken ct)
        {
            var categories = await GetAllCategoriesAsync(ct);

            return categories.FirstOrDefault(c => c.Id == id);
        }

        public async Task UpdateCategoryAsync(
            ChessTaskCategory category,
            CancellationToken ct)
        {
            var categories = await GetAllCategoriesAsync(ct);

            var index = categories.FindIndex(c => c.Id == category.Id);

            if (index == -1)
                throw new InvalidOperationException("Category not found");

            categories[index] = category;

            await WriteCategoriesAsync(categories, ct);
        }

        private async Task WriteCategoriesAsync(
            IEnumerable<ChessTaskCategory> categories,
            CancellationToken ct)
        {
            var categoriesData = categories
                .Select(ChessTaskCategoryMapper.ToData)
                .ToList();

            var json = JsonSerializer.Serialize(categoriesData, JsonOptions);

            await File.WriteAllTextAsync(
                _storageOptions.ChessTaskCategoriesFilePath,
                json,
                ct);
        }

        private void EnsureFileExists()
        {
            var filePath = _storageOptions.ChessTaskCategoriesFilePath;
            var directory = Path.GetDirectoryName(filePath);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            if (!File.Exists(filePath))
                File.WriteAllText(filePath, "[]");
        }

        public async Task<int> GetNextIdAsync(CancellationToken ct)
        {
            var categories = await GetAllCategoriesAsync(ct);

            return categories.Count == 0
                ? 1
                : checked(categories.Max(c => c.Id) + 1);
        }
    }
}