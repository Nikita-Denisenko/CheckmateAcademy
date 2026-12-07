namespace CheckmateAcademy.Application.DTOs.Requests.ChessTasks
{
    public record SolveChessTaskRequest
    {
        public int UserId { get; init; }
        public int TaskId { get; init; }
        public string Move { get; init; } = string.Empty;
    }
}
