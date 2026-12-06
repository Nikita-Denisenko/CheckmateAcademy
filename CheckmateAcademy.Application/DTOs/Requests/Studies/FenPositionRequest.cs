using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record FenPositionRequest(
        IReadOnlyList<PieceSetupRequest> Pieces,
        Color SideToMove,
        string CastlingAvailability,
        int? EnPassantRow,
        int? EnPassantColumn,
        int HalfmoveClock,
        int FullmoveNumber);
}
