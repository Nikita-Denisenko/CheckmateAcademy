using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Infrastructure.Configuration;
using CheckmateAcademy.Infrastructure.Mappers;
using System.Text.Json;

namespace CheckmateAcademy.Infrastructure.Repositories;

public class CourseRepository : ICourseRepository
{
    private readonly StorageOptions _storageOptions;
    private readonly ILessonRepository _lessonRepository;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    public CourseRepository(
        StorageOptions storageOptions,
        ILessonRepository lessonRepository)
    {
        _storageOptions = storageOptions
            ?? throw new ArgumentNullException(nameof(storageOptions));
        _lessonRepository = lessonRepository
            ?? throw new ArgumentNullException(nameof(lessonRepository));
    }

    public async Task CreateCourseAsync(
        Course course,
        CancellationToken ct)
    {
        var courses = await ReadCourseDataAsync(ct);

        courses.Add(CourseMapper.ToData(course));

        await WriteCourseDataAsync(courses, ct);
    }

    public async Task DeleteCourseAsync(
        int id,
        CancellationToken ct)
    {
        var courses = await ReadCourseDataAsync(ct);

        var removedCount = courses.RemoveAll(c => c.Id == id);

        if (removedCount == 0)
            return;

        await WriteCourseDataAsync(courses, ct);
    }

    public async Task<List<Course>> GetAllCoursesAsync(
        CancellationToken ct)
    {
        var coursesData = await ReadCourseDataAsync(ct);
        var courses = new List<Course>(coursesData.Count);

        foreach (var courseData in coursesData)
        {
            var lessons = await _lessonRepository.GetLessonsByCourseIdAsync(
                courseData.Id,
                ct);

            courses.Add(CourseMapper.ToDomain(courseData, lessons));
        }

        return courses;
    }

    public async Task<Course?> GetCourseByIdAsync(
        int id,
        CancellationToken ct)
    {
        var coursesData = await ReadCourseDataAsync(ct);

        var courseData = coursesData.FirstOrDefault(c => c.Id == id);

        if (courseData is null)
            return null;

        var lessons = await _lessonRepository.GetLessonsByCourseIdAsync(
            id,
            ct);

        return CourseMapper.ToDomain(courseData, lessons);
    }

    public async Task UpdateCourseAsync(
        Course course,
        CancellationToken ct)
    {
        var courses = await ReadCourseDataAsync(ct);

        var index = courses.FindIndex(c => c.Id == course.Id);

        if (index == -1)
            return;

        courses[index] = CourseMapper.ToData(course);

        await WriteCourseDataAsync(courses, ct);
    }

    public async Task<int> GetNextIdAsync(
        CancellationToken ct)
    {
        var courses = await ReadCourseDataAsync(ct);

        return courses.Count == 0
            ? 1
            : checked(courses.Max(c => c.Id) + 1);
    }

    private async Task<List<CourseData>> ReadCourseDataAsync(
        CancellationToken ct)
    {
        EnsureFileExists();

        var json = await File.ReadAllTextAsync(
            _storageOptions.CoursesFilePath,
            ct);

        return JsonSerializer.Deserialize<List<CourseData>>(
            json,
            JsonOptions) ?? [];
    }

    private async Task WriteCourseDataAsync(
        List<CourseData> courses,
        CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(courses, JsonOptions);

        await File.WriteAllTextAsync(
            _storageOptions.CoursesFilePath,
            json,
            ct);
    }

    private void EnsureFileExists()
    {
        var filePath = _storageOptions.CoursesFilePath;
        var directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        if (!File.Exists(filePath))
            File.WriteAllText(filePath, "[]");
    }
}
