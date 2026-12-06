namespace CheckmateAcademy.Application.DTOs.Responses.Studies
{
    public sealed record StudyListItemResponse(
        int Id,
        string Name,
        string? Description,
        int ChaptersCount);
}
