using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Domain.ValueObjects.Game
{
    public sealed record FenPosition(
    ChessBoardSetup Setup,
    Color SideToMove,
    string CastlingAvailability,
    BoardPosition? EnPassantTarget,
    int HalfmoveClock,
    int FullmoveNumber);
}
