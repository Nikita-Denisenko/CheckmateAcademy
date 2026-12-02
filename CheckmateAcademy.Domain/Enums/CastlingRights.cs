namespace CheckmateAcademy.Domain.Enums
{
    [Flags]
    public enum CastlingRights
    {
        None = 0,
        WhiteKingSide = 1,
        WhiteQueenSide = 2,
        BlackKingSide = 4,
        BlackQueenSide = 8,

        All = WhiteKingSide |
              WhiteQueenSide |
              BlackKingSide |
              BlackQueenSide
    }
}
