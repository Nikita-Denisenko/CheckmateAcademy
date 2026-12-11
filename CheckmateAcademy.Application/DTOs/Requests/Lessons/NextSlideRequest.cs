namespace CheckmateAcademy.Application.DTOs.Requests.Courses;

public record NextSlideRequest
{
    public int CourseId { get; init; }
    public int LessonId { get; init; }
}
