using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities.Chess
{
    public class Rook : Piece
    {
        public Rook(Color color, BoardPosition position)
            : base(color, position)
        {
        }

        public override string Name => nameof(Rook);

        public override bool IsValidMove(BoardPosition newPosition)
        {
            return newPosition != Position &&
                   (newPosition.Row == Position.Row ||
                    newPosition.Column == Position.Column);
        }
    }
}

