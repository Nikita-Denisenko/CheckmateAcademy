using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;

namespace CheckmateAcademy.Infrastructure.ChessEngine
{
    public sealed class ChessFenConverter : IFenConverter
    {
        public FenPosition FromFen(string fen)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fen);

            return FenConverter.FromFen(fen);
        }

        public string ToFen(FenPosition position)
        {
            ArgumentNullException.ThrowIfNull(position);

            return FenConverter.ToFen(position);
        }
    }
}
