using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.Interfaces.ChessEngine
{
    public interface ISanConverter
    {
        string ToSan(
            Move move,
            ChessBoard board,
            string? suffix = null);
    }
}
