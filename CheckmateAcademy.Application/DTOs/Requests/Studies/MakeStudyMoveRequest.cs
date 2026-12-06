using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record MakeStudyMoveRequest(
        int StudyId,
        int ChapterId,
        int? ParentNodeId,
        int FromRow,
        int FromColumn,
        int ToRow,
        int ToColumn,
        MoveType Type = MoveType.Normal,
        PieceType? Promotion = null,
        string? Comment = null);
}
