namespace CheckmateAcademy.Application.DataModels
{
    public sealed class GameData
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int BotId { get; set; }
        public string PlayerColor { get; set; } = "White";
        public string InitialFen { get; set; } = string.Empty;
        public List<string> Moves { get; set; } = [];
        public string Result { get; set; } = "*";
        public DateTime? StartedAt { get; set; }
    }
}
