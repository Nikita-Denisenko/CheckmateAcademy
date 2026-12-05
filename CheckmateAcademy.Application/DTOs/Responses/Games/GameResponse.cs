namespace CheckmateAcademy.Application.DTOs.Responses.Games
{
    public sealed class GameResponse
    {
        public int Id { get; init; }
        public int BotId { get; init; }
        public string PlayerColor { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public string? Winner { get; init; }
        public bool IsFinished { get; init; }
        public bool CanUndo { get; init; }
        public string Fen { get; init; } = string.Empty;
        public DateTime? StartedAt { get; init; }
        public List<GamePieceResponse> Pieces { get; init; } = [];
        public List<string> Moves { get; init; } = [];
    }
}
