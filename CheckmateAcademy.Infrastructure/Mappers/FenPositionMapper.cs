using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Infrastructure.Mappers
{
    public static class FenPositionMapper
    {
        public static FenPosition ToDomain(FenPositionData data)
        {
            ArgumentNullException.ThrowIfNull(data);

            BoardPosition? enPassantTarget = null;

            if (data.EnPassantRow.HasValue && data.EnPassantColumn.HasValue)
            {
                enPassantTarget = new BoardPosition(
                    data.EnPassantRow.Value,
                    data.EnPassantColumn.Value);
            }
            else if (data.EnPassantRow.HasValue || data.EnPassantColumn.HasValue)
            {
                throw new ArgumentException("En passant coordinates must both be specified or both be null.");
            }

            return new FenPosition(
                ChessBoardSetupMapper.ToDomain(data.Setup),
                Enum.Parse<Color>(data.SideToMove, true),
                data.CastlingAvailability,
                enPassantTarget,
                data.HalfmoveClock,
                data.FullmoveNumber);
        }

        public static FenPositionData ToData(FenPosition position)
        {
            ArgumentNullException.ThrowIfNull(position);

            return new FenPositionData
            {
                Setup = ChessBoardSetupMapper.ToData(position.Setup),
                SideToMove = position.SideToMove.ToString(),
                CastlingAvailability = position.CastlingAvailability,
                EnPassantRow = position.EnPassantTarget?.Row,
                EnPassantColumn = position.EnPassantTarget?.Column,
                HalfmoveClock = position.HalfmoveClock,
                FullmoveNumber = position.FullmoveNumber
            };
        }
    }
}
