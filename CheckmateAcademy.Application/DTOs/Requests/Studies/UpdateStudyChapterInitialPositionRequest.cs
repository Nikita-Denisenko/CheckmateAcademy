namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record UpdateStudyChapterInitialPositionRequest(
        int StudyId,
        int ChapterId,
        FenPositionRequest InitialPosition);
}
