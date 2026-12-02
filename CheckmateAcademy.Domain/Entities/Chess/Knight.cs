using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities.Chess
{
    public class Knight : Piece
    {
        public Knight(Color color, BoardPosition position)
            : base(color, position)
        {
        }

        public override string Name => nameof(Knight);

        public override bool CanJumpOverPieces => true;

        public override bool IsValidMove(BoardPosition newPosition)
        {
            int row = Math.Abs(newPosition.Row - Position.Row);
            int column = Math.Abs(newPosition.Column - Position.Column);

            return (row == 2 && column == 1) ||
                   (row == 1 && column == 2);
        }
    }
}

