namespace CheckmateAcademy.Application.DataModels
{
    public record ChessBoardSetupData
    {
        public List<PieceSetupData> Pieces { get; set; } = [];
    }
}
