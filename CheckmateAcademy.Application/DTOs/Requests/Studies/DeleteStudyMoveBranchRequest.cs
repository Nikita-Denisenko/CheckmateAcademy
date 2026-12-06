namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record DeleteStudyMoveBranchRequest(
        int StudyId,
        int ChapterId,
        int NodeId);
}
