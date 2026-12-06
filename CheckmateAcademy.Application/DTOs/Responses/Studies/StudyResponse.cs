namespace CheckmateAcademy.Application.DTOs.Responses.Studies
{
    public sealed record StudyResponse(
        int Id,
        string Name,
        string? Description,
        IReadOnlyList<StudyChapterResponse> Chapters);
}
