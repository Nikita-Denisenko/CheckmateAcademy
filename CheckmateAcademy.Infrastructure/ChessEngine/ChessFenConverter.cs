using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;

namespace CheckmateAcademy.Infrastructure.ChessEngine;

public sealed class ChessFenConverter : IFenConverter
{
    public string ToFen(FenPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);

        return FenConverter.ToFen(position);
    }
}
