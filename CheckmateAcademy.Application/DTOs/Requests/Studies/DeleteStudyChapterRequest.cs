namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record DeleteStudyChapterRequest(
        int StudyId,
        int ChapterId);
}
