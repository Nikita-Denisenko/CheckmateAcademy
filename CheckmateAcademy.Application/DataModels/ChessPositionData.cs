namespace CheckmateAcademy.Application.DataModels;

public record ChessPositionData
{
    public string SideToMove { get; set; } = "White";
    public string CastlingRights { get; set; } = "None";
    public int? EnPassantTargetRow { get; set; }
    public int? EnPassantTargetColumn { get; set; }
    public int HalfmoveClock { get; set; }
    public int FullmoveNumber { get; set; } = 1;
}
