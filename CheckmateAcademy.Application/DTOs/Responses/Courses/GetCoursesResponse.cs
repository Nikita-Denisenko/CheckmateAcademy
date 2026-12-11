namespace CheckmateAcademy.Application.DTOs.Responses.Courses;

public record GetCoursesResponse
{
    public IReadOnlyCollection<CourseListItemResponse> Courses { get; init; } = [];
}
