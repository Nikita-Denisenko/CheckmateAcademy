
namespace CheckmateAcademy.Application.DTOs.Requests.ChessTasks
{
    public record GetNextChessTaskRequest
    {
        public int UserId { get; init; }
        public int? CategoryId { get; init; }
    }
}

