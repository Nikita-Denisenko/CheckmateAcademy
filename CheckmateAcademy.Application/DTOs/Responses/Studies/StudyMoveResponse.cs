using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.DTOs.Responses.Studies
{
    public sealed record StudyMoveResponse(
        int FromRow,
        int FromColumn,
        int ToRow,
        int ToColumn,
        MoveType Type,
        PieceType? Promotion,
        string Notation,
        string? Comment);
}
