namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record CreateStudyRequest(
        string Name,
        string? Description);
}
