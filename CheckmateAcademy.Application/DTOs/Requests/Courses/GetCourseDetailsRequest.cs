namespace CheckmateAcademy.Application.DTOs.Requests.Courses;

public record GetCourseDetailsRequest
{
    public int CourseId { get; init; }
}
