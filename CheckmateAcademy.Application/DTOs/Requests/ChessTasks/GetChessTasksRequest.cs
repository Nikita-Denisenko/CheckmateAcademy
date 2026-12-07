namespace CheckmateAcademy.Application.DTOs.Requests.ChessTasks
{
    public record GetChessTasksRequest
    {
        public int? CategoryId { get; init; }
    }
}
