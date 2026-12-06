using CheckmateAcademy.Application.DTOs.Requests.Studies;
using CheckmateAcademy.Application.DTOs.Responses.Studies;

namespace CheckmateAcademy.Application.Interfaces.Services
{
    public interface IStudyService
    {
        Task<IReadOnlyList<StudyListItemResponse>> GetStudiesAsync(
            GetStudiesRequest request,
            CancellationToken ct);

        Task<StudyResponse> GetStudyAsync(
            GetStudyRequest request,
            CancellationToken ct);

        Task<StudyResponse> CreateStudyAsync(
            CreateStudyRequest request,
            CancellationToken ct);

        Task UpdateStudyInfoAsync(
            UpdateStudyInfoRequest request,
            CancellationToken ct);

        Task DeleteStudyAsync(
            DeleteStudyRequest request,
            CancellationToken ct);

        Task<StudyResponse> CreateStudyChapterAsync(
            CreateStudyChapterRequest request,
            CancellationToken ct);

        Task UpdateStudyChapterInfoAsync(
            UpdateStudyChapterInfoRequest request,
            CancellationToken ct);

        Task UpdateStudyChapterInitialPositionAsync(
            UpdateStudyChapterInitialPositionRequest request,
            CancellationToken ct);

        Task DeleteStudyChapterAsync(
            DeleteStudyChapterRequest request,
            CancellationToken ct);

        Task<StudyResponse> MakeMoveAsync(
            MakeStudyMoveRequest request,
            CancellationToken ct);

        Task<StudyResponse> DeleteMoveBranchAsync(
            DeleteStudyMoveBranchRequest request,
            CancellationToken ct);
    }
}
