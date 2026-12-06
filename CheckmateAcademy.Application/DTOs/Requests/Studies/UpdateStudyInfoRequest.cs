namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record UpdateStudyInfoRequest(
        int StudyId,
        string Name,
        string? Description);
}
