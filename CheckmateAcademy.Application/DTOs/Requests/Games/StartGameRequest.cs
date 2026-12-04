using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Application.DTOs.Requests.Games
{
    public sealed class StartGameRequest
    {
        public int BotId { get; init; }
        public Color? PlayerColor { get; init; }
    }
}
