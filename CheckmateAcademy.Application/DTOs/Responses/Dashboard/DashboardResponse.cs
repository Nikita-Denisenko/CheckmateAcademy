
namespace CheckmateAcademy.Application.DTOs.Responses.Dashboard;

public record DashboardResponse(
    string UserName,
    string? AvatarUrl,
    int UnreadNotificationsCount,
    DashboardStatisticsResponse Statistics,
    IReadOnlyList<DashboardCourseResponse> MyCourses,
    IReadOnlyList<DashboardCourseResponse> RecommendedCourses);
