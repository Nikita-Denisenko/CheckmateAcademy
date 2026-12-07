using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.Interfaces.ChessEngine
{
    public interface ISanParser
    {
        Move Parse(string san, ChessBoard board);
    }
}
