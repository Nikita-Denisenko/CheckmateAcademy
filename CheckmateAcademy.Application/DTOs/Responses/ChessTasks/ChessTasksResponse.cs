namespace CheckmateAcademy.Application.DTOs.Responses.ChessTasks
{
    public record ChessTasksResponse
    {
        public List<ChessTaskResponse> Tasks { get; init; } = [];
    }
}
