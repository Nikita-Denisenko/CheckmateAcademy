namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record CreateStudyChapterRequest(
        int StudyId,
        string Title,
        FenPositionRequest? InitialPosition = null);
}
