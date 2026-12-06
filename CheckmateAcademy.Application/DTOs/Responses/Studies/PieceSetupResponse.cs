using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.DTOs.Responses.Studies
{
    public sealed record PieceSetupResponse(
        PieceType Type,
        Color Color,
        int Row,
        int Column,
        bool HasMoved);
}