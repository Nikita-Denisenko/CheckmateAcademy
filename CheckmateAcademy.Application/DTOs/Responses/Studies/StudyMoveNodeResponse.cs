namespace CheckmateAcademy.Application.DTOs.Responses.Studies
{
    public sealed record StudyMoveNodeResponse(
        int Id,
        StudyMoveResponse Move,
        IReadOnlyList<StudyMoveNodeResponse> NextMoves);
}
