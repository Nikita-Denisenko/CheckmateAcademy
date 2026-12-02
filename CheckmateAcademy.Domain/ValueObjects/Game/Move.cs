using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Exceptions;

namespace CheckmateAcademy.Domain.ValueObjects.Game
{
    public sealed record Move
    {
        public BoardPosition From { get; }
        public BoardPosition To { get; }
        public MoveType Type { get; }
        public PieceType? Promotion { get; }

        public Move(
            BoardPosition from,
            BoardPosition to,
            MoveType type = MoveType.Normal,
            PieceType? promotion = null)
        {
            if (from == to)
                throw new DomainException(
                    "From and To positions cannot be the same.");

            if (!Enum.IsDefined(type))
                throw new DomainException("Invalid move type.");

            if (promotion.HasValue &&
                promotion.Value is not (
                    PieceType.Queen or
                    PieceType.Rook or
                    PieceType.Bishop or
                    PieceType.Knight))
            {
                throw new DomainException(
                    "Invalid promotion piece.");
            }

            if (type != MoveType.Normal && promotion.HasValue)
                throw new DomainException(
                    "Promotion cannot be combined with this move type.");

            From = from;
            To = to;
            Type = type;
            Promotion = promotion;
        }
    }
}
