using CheckmateAcademy.Application.DTOs.Responses.Chess;
using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Application.DTOs.Responses.Studies
{
    public sealed record StudyChapterResponse(
        int Id,
        string Title,
        int Order,
        FenPositionResponse InitialPosition,
        ChessBoardResponse CurrentBoard,
        IReadOnlyList<StudyMoveNodeResponse> Moves);
}
