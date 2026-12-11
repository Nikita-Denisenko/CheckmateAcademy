namespace CheckmateAcademy.Application.DTOs.Requests.Lessons;

public record OpenLessonRequest
{
    public int CourseId { get; init; }
    public int LessonId { get; init; }
}
