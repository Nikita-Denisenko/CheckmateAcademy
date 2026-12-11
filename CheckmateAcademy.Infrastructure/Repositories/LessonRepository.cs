
using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Infrastructure.Configuration;
using CheckmateAcademy.Infrastructure.Mappers;
using System.Text.Json;

namespace CheckmateAcademy.Infrastructure.Repositories;

public class LessonRepository : ILessonRepository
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

    public LessonRepository(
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

    public async Task CreateLessonAsync(
        Lesson lesson,
        int courseId,
        CancellationToken ct)
    {
        var lessons = await ReadLessonDataAsync(ct);

        lessons.Add(LessonMapper.ToData(
            lesson,
            courseId,
            _fenConverter,
            _sanConverter));

        await WriteLessonDataAsync(lessons, ct);
    }

    public async Task DeleteLessonAsync(
        int id,
        int courseId,
        CancellationToken ct)
    {
        var lessons = await ReadLessonDataAsync(ct);

        var lesson = lessons.FirstOrDefault(
            l => l.Id == id && l.CourseId == courseId);

        if (lesson is null)
            return;

        lessons.Remove(lesson);

        await WriteLessonDataAsync(lessons, ct);
    }

    public async Task<List<Lesson>> GetAllLessonsAsync(
        CancellationToken ct)
    {
        var lessonsData = await ReadLessonDataAsync(ct);

        return lessonsData
            .Select(data => LessonMapper.ToDomain(
                data,
                _fenConverter,
                _sanParser))
            .ToList();
    }

    public async Task<List<Lesson>> GetLessonsByCourseIdAsync(
        int courseId,
        CancellationToken ct)
    {
        var lessonsData = await ReadLessonDataAsync(ct);

        return lessonsData
            .Where(l => l.CourseId == courseId)
            .Select(data => LessonMapper.ToDomain(
                data,
                _fenConverter,
                _sanParser))
            .ToList();
    }

    public async Task<Lesson?> GetLessonByIdAsync(
        int id,
        CancellationToken ct)
    {
        var lessonsData = await ReadLessonDataAsync(ct);

        var lessonData = lessonsData.FirstOrDefault(l => l.Id == id);

        return lessonData is null
            ? null
            : LessonMapper.ToDomain(
                lessonData,
                _fenConverter,
                _sanParser);
    }

    public async Task UpdateLessonAsync(
        Lesson lesson,
        int courseId,
        CancellationToken ct)
    {
        var lessons = await ReadLessonDataAsync(ct);

        var index = lessons.FindIndex(
            l => l.Id == lesson.Id && l.CourseId == courseId);

        if (index == -1)
            throw new InvalidOperationException("Lesson not found");

        lessons[index] = LessonMapper.ToData(
            lesson,
            courseId,
            _fenConverter,
            _sanConverter);

        await WriteLessonDataAsync(lessons, ct);
    }

    public async Task<int> GetNextIdAsync(
        CancellationToken ct)
    {
        var lessons = await ReadLessonDataAsync(ct);

        return lessons.Count == 0
            ? 1
            : checked(lessons.Max(l => l.Id) + 1);
    }

    private async Task<List<LessonData>> ReadLessonDataAsync(
        CancellationToken ct)
    {
        EnsureFileExists();

        var json = await File.ReadAllTextAsync(
            _storageOptions.LessonsFilePath,
            ct);

        return JsonSerializer.Deserialize<List<LessonData>>(
            json,
            JsonOptions) ?? [];
    }

    private async Task WriteLessonDataAsync(
        List<LessonData> lessons,
        CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(lessons, JsonOptions);

        await File.WriteAllTextAsync(
            _storageOptions.LessonsFilePath,
            json,
            ct);
    }

    private void EnsureFileExists()
    {
        var filePath = _storageOptions.LessonsFilePath;
        var directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        if (!File.Exists(filePath))
            File.WriteAllText(filePath, "[]");
    }
}

