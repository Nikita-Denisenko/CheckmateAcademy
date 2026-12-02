using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities.Chess
{
    public class Queen : Piece
    {
        public Queen(Color color, BoardPosition position)
            : base(color, position)
        {
        }

        public override string Name => nameof(Queen);

        public override bool IsValidMove(BoardPosition newPosition)
        {
            int row = Math.Abs(newPosition.Row - Position.Row);
            int column = Math.Abs(newPosition.Column - Position.Column);

            return newPosition != Position &&
                   (row == 0 || column == 0 || row == column);
        }
    }
}

