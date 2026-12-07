using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.Interfaces.ChessEngine
{
    public interface IFenConverter
    {
        string ToFen(FenPosition position);

        FenPosition FromFen(string fen);
    }
}