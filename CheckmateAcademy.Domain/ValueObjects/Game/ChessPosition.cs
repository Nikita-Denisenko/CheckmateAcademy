using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Domain.ValueObjects.Game
{
    public sealed record ChessPosition
    {
        public Color SideToMove { get; init; }

        public CastlingRights CastlingRights { get; init; }

        public BoardPosition? EnPassantTarget { get; init; }

        public int HalfmoveClock { get; init; }

        public int FullmoveNumber { get; init; }

        public ChessPosition(
            Color sideToMove = Color.White,
            CastlingRights castlingRights = CastlingRights.None,
            BoardPosition? enPassantTarget = null,
            int halfmoveClock = 0,
            int fullmoveNumber = 1)
        {
            if (halfmoveClock < 0)
                throw new ArgumentOutOfRangeException(nameof(halfmoveClock));

            if (fullmoveNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(fullmoveNumber));

            if (!Enum.IsDefined(sideToMove))
                throw new ArgumentOutOfRangeException(nameof(sideToMove));

            if ((castlingRights & ~CastlingRights.All) != 0)
                throw new ArgumentOutOfRangeException(nameof(castlingRights));

            SideToMove = sideToMove;
            CastlingRights = castlingRights;
            EnPassantTarget = enPassantTarget;
            HalfmoveClock = halfmoveClock;
            FullmoveNumber = fullmoveNumber;
        }

        public static ChessPosition Initial => new(
            Color.White,
            CastlingRights.All,
            null,
            0,
            1);
    }
}
