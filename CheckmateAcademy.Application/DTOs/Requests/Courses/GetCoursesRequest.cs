namespace CheckmateAcademy.Application.DTOs.Requests.Courses;

public record GetCoursesRequest
{
    public CourseFilter Filter { get; init; } = CourseFilter.All;
}
