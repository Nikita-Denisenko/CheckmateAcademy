namespace CheckmateAcademy.Application.DTOs.Responses.ChessTasks
{
    public record SolveChessTaskResponse
    {
        public bool IsCorrect { get; init; }
        public bool IsCompleted { get; init; }
        public string Message { get; init; } = string.Empty;
        public string Fen { get; init; } = string.Empty;
    }
}
