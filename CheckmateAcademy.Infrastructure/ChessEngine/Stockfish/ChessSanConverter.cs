using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;

namespace CheckmateAcademy.Infrastructure.ChessEngine
{
    public sealed class ChessSanConverter : ISanConverter
    {
        public string ToSan(
            Move move,
            ChessBoard board,
            string? suffix = null)
        {
            ArgumentNullException.ThrowIfNull(move);
            ArgumentNullException.ThrowIfNull(board);

            return SanConverter.ToSan(move, board, suffix);
        }
    }
}
