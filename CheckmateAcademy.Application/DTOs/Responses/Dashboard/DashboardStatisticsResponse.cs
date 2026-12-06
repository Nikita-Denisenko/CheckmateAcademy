namespace CheckmateAcademy.Application.DTOs.Responses.Dashboard;

public record DashboardStatisticsResponse(
    int TotalPoints,
    int SolvedTasksCount,
    int GamesCount,
    int ActiveCoursesCount,
    int CompletedCoursesCount,
    int StudiesCount);