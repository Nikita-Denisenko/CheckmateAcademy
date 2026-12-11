
using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Infrastructure.Configuration;
using CheckmateAcademy.Infrastructure.Mappers;
using System.Text.Json;

namespace CheckmateAcademy.Infrastructure.Repositories;

public class ExerciseRepository : IExerciseRepository
{
    private readonly StorageOptions _storageOptions;
    private readonly IFenConverter _fenConverter;
    private readonly ISanConverter _sanConverter;
    private readonly ISanParser _sanParser;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    public ExerciseRepository(
        StorageOptions storageOptions,
        IFenConverter fenConverter,
        ISanConverter sanConverter,
        ISanParser sanParser)
    {
        _storageOptions = storageOptions
            ?? throw new ArgumentNullException(nameof(storageOptions));

        _fenConverter = fenConverter
            ?? throw new ArgumentNullException(nameof(fenConverter));

        _sanConverter = sanConverter
            ?? throw new ArgumentNullException(nameof(sanConverter));

        _sanParser = sanParser
            ?? throw new ArgumentNullException(nameof(sanParser));
    }

    public async Task CreateExerciseAsync(Exercise exercise, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        var exercises = await GetAllExercisesAsync(ct);

        exercises.Add(exercise);

        await WriteExercisesAsync(exercises, ct);
    }

    public async Task DeleteExerciseAsync(int id, CancellationToken ct)
    {
        var exercises = await GetAllExercisesAsync(ct);

        var exercise = exercises.FirstOrDefault(e => e.Id == id)
            ?? throw new InvalidOperationException("Exercise not found");

        exercises.Remove(exercise);

        await WriteExercisesAsync(exercises, ct);
    }

    public async Task<List<Exercise>> GetAllExercisesAsync(CancellationToken ct)
    {
        EnsureFileExists();

        var json = await File.ReadAllTextAsync(
            _storageOptions.ExercisesFilePath,
            ct);

        var exercisesData = JsonSerializer.Deserialize<List<ExerciseData>>(
            json,
            JsonOptions) ?? [];

        return exercisesData
            .Select(data => ExerciseMapper.ToDomain(
                data,
                _fenConverter,
                _sanParser))
            .ToList();
    }

    public async Task<Exercise?> GetExerciseByIdAsync(int id, CancellationToken ct)
    {
        var exercises = await GetAllExercisesAsync(ct);

        return exercises.FirstOrDefault(e => e.Id == id);
    }

    public async Task UpdateExerciseAsync(Exercise exercise, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(exercise);

        var exercises = await GetAllExercisesAsync(ct);

        var index = exercises.FindIndex(e => e.Id == exercise.Id);

        if (index == -1)
            throw new InvalidOperationException("Exercise not found");

        exercises[index] = exercise;

        await WriteExercisesAsync(exercises, ct);
    }

    public async Task<int> GetNextIdAsync(CancellationToken ct)
    {
        var exercises = await GetAllExercisesAsync(ct);

        return exercises.Count == 0
            ? 1
            : checked(exercises.Max(e => e.Id) + 1);
    }

    private async Task WriteExercisesAsync(
        IEnumerable<Exercise> exercises,
        CancellationToken ct)
    {
        var exercisesData = exercises
            .Select(exercise => ExerciseMapper.ToData(
                exercise,
                _fenConverter,
                _sanConverter))
            .ToList();

        var json = JsonSerializer.Serialize(exercisesData, JsonOptions);

        await File.WriteAllTextAsync(
            _storageOptions.ExercisesFilePath,
            json,
            ct);
    }

    private void EnsureFileExists()
    {
        var filePath = _storageOptions.ExercisesFilePath;
        var directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        if (!File.Exists(filePath))
            File.WriteAllText(filePath, "[]");
    }
}
