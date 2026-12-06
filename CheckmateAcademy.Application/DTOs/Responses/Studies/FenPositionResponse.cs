using CheckmateAcademy.Application.DTOs.Responses.Chess;
using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Application.DTOs.Responses.Studies
{
    public sealed record FenPositionResponse(
        ChessBoardResponse Setup,
        Color SideToMove,
        string CastlingAvailability,
        int? EnPassantRow,
        int? EnPassantColumn,
        int HalfmoveClock,
        int FullmoveNumber);
}
