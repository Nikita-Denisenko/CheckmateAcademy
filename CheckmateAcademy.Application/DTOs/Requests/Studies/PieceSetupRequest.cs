using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.DTOs.Requests.Studies
{
    public sealed record PieceSetupRequest(
        PieceType Type,
        Color Color,
        int Row,
        int Column,
        bool HasMoved);
}
