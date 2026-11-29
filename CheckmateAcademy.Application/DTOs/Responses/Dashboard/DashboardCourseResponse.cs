namespace CheckmateAcademy.Application.DTOs.Responses.Dashboard;

public record DashboardCourseResponse(
    int Id,
    string Title,
    string? Description,
    int ProgressPercentage,
    int LessonsCount,
    int CompletedLessonsCount);

