using CheckmateAcademy.Application.DTOs.Requests.Courses;
using CheckmateAcademy.Application.DTOs.Requests.Lessons;
using CheckmateAcademy.Application.DTOs.Responses.Courses;

namespace CheckmateAcademy.Application.Interfaces.Services;

public interface ILessonService
{
    Task<OpenLessonResponse> OpenLessonAsync(
        OpenLessonRequest request,
        CancellationToken ct);

    Task<OpenLessonResponse> NextSlideAsync(
        NextSlideRequest request,
        CancellationToken ct);
}
