namespace CheckmateAcademy.Application.DTOs.Responses.Courses;

public record GetCourseDetailsResponse
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int LessonsCount { get; init; }
    public bool IsEnrolled { get; init; }
    public int CompletedLessonsCount { get; init; }
    public int ProgressPercentage { get; init; }
    public string ImagePath { get; init; } = string.Empty;
}
