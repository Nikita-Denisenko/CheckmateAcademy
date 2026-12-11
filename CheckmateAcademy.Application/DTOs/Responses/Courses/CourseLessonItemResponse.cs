namespace CheckmateAcademy.Application.DTOs.Responses.Courses;

public record CourseLessonItemResponse
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public int Order { get; init; }
    public bool IsCompleted { get; init; }
    public bool IsCurrent { get; init; }
}
