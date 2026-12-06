using CheckmateAcademy.Application.DTOs.Responses.Chess;
using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Application.DTOs.Responses.Studies
{
    public sealed record ChessBoardResponse(
        IReadOnlyList<PieceSetupResponse> Pieces,
        Color SideToMove,
        CastlingRights CastlingRights,
        int? EnPassantRow,
        int? EnPassantColumn,
        int HalfmoveClock,
        int FullmoveNumber);
}