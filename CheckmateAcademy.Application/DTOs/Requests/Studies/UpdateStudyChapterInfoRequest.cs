namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record UpdateStudyChapterInfoRequest(
        int StudyId,
        int ChapterId,
        string Title);
}
