using CheckmateAcademy.Application.DTOs.Requests.Courses;
using CheckmateAcademy.Application.DTOs.Responses.Courses;

namespace CheckmateAcademy.Application.Interfaces.Services;

public interface ICourseService
{
    Task<GetCoursesResponse> GetCoursesAsync(
        GetCoursesRequest request,
        CancellationToken ct);

    Task<GetCourseDetailsResponse> GetCourseDetailsAsync(
        GetCourseDetailsRequest request,
        CancellationToken ct);

    Task<EnrollCourseResponse> EnrollCourseAsync(
        EnrollCourseRequest request,
        CancellationToken ct);

    Task LeaveCourseAsync(
        LeaveCourseRequest request,
        CancellationToken ct);
}
