using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities.Chess
{
    public class King : Piece
    {
        public King(Color color, BoardPosition position)
            : base(color, position)
        {
        }

        public override string Name => nameof(King);

        public override bool IsValidMove(BoardPosition newPosition)
        {
            int row = Math.Abs(newPosition.Row - Position.Row);
            int column = Math.Abs(newPosition.Column - Position.Column);

            return newPosition != Position &&
                   row <= 1 &&
                   column <= 1;
        }
    }
}
