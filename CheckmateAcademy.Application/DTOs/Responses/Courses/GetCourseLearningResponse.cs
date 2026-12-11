namespace CheckmateAcademy.Application.DTOs.Responses.Courses;

public record GetCourseLearningResponse
{
    public int CourseId { get; init; }
    public string CourseName { get; init; } = string.Empty;

    public IReadOnlyCollection<CourseLessonItemResponse> Lessons { get; init; } = [];

    public LessonLearningResponse? CurrentLesson { get; init; }
}
