using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;

namespace CheckmateAcademy.Infrastructure.ChessEngine
{
    public sealed class ChessSanParser : ISanParser
    {
        public Move Parse(string san, ChessBoard board)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(san);
            ArgumentNullException.ThrowIfNull(board);

            return SanParser.Parse(san, board);
        }
    }
}
