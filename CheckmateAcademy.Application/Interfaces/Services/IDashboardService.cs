using CheckmateAcademy.Application.DTOs.Requests.Dashboard;
using CheckmateAcademy.Application.DTOs.Responses.Dashboard;

namespace CheckmateAcademy.Application.Interfaces.Services;

public interface IDashboardService
{
    Task<DashboardResponse> GetDashboardAsync(
        GetDashboardRequest request,
        CancellationToken ct);
}

