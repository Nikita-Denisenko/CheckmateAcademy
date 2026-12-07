namespace CheckmateAcademy.Application.DTOs.Requests.ChessTasks
{
    public record UpdateChessTaskRequest
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string Fen { get; init; } = string.Empty;
        public List<string> Solution { get; init; } = [];
        public int CategoryId { get; init; }
    }
}
