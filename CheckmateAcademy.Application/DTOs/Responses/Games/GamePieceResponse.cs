namespace CheckmateAcademy.Application.DTOs.Responses.Games
{
    public sealed class GamePieceResponse
    {
        public string Type { get; init; } = string.Empty;
        public string Color { get; init; } = string.Empty;
        public int Row { get; init; }
        public int Column { get; init; }
    }
}
