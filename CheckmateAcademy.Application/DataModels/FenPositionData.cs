namespace CheckmateAcademy.Application.DataModels
{
    public sealed record FenPositionData
    {
        public ChessBoardSetupData Setup { get; set; } = null!;
        public string SideToMove { get; set; } = null!;
        public string CastlingAvailability { get; set; } = null!;
        public int? EnPassantRow { get; set; }
        public int? EnPassantColumn { get; set; }
        public int HalfmoveClock { get; set; }
        public int FullmoveNumber { get; set; }
    }
}
