namespace CheckmateAcademy.Application.DTOs.Responses.ChessTasks
{
    public record ChessTaskResponse
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string Fen { get; init; } = string.Empty;
        public int CategoryId { get; init; }
        public string CategoryName { get; init; } = string.Empty;
    }
}
