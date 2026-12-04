namespace CheckmateAcademy.Application.DTOs.Requests.Games
{
    public sealed class MakeGameMoveRequest
    {
        public int GameId { get; init; }
        public string Move { get; init; } = string.Empty;
    }
}
