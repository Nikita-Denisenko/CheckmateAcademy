namespace CheckmateAcademy.Application.DTOs.Responses.Courses;

public record EnrollCourseResponse
{
    public int CourseId { get; init; }
    public bool IsEnrolled { get; init; }
}
