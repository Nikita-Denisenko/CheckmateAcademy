
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;
using Xunit;

namespace CheckmateAcademy.Tests;

public class FenConverterTests
{
    [Fact]
    public void InitialPosition_ShouldConvertToCorrectFen()
    {
        var board = new ChessBoard();

        var position = new FenPosition(
            board.CreateSetup(),
            board.Position.SideToMove,
            "KQkq",
            board.Position.EnPassantTarget,
            board.Position.HalfmoveClock,
            board.Position.FullmoveNumber);

        var fen = FenConverter.ToFen(position);

        Assert.Equal(
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            fen);
    }

    [Fact]
    public void ToFen_ShouldPreserveCastlingAvailabilityOrder()
    {
        var setup = FenConverter.FromFen(
            "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1").Setup;

        var position = new FenPosition(
            setup,
            Color.White,
            "qkQK",
            null,
            0,
            1);

        var fen = FenConverter.ToFen(position);

        Assert.Contains(" qkQK ", fen);
    }


    [Fact]
    public void FromFen_ShouldRestoreSideToMove()
    {
        var position = FenConverter.FromFen(
            "8/8/8/8/8/8/8/K6k b - - 0 1");

        Assert.Equal(Color.Black, position.SideToMove);
    }

    [Fact]
    public void FromFen_ShouldRestoreCastlingAvailability()
    {
        var position = FenConverter.FromFen(
            "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        Assert.Equal("KQkq", position.CastlingAvailability);
    }

    [Fact]
    public void FromFen_ShouldRestoreEnPassantTarget()
    {
        var position = FenConverter.FromFen(
            "8/8/8/3pP3/8/8/8/4K2k w - d6 0 1");

        Assert.NotNull(position.EnPassantTarget);

        Assert.Equal(3, position.EnPassantTarget.Value.Row);
        Assert.Equal(4, position.EnPassantTarget.Value.Column);
    }

    [Fact]
    public void FromFen_ShouldRestoreMoveCounters()
    {
        var position = FenConverter.FromFen(
            "8/8/8/8/8/8/8/K6k b - - 17 42");

        Assert.Equal(17, position.HalfmoveClock);
        Assert.Equal(42, position.FullmoveNumber);
    }

    [Fact]
    public void FromFen_ShouldRestorePieceCount()
    {
        var position = FenConverter.FromFen(
            "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

        Assert.Equal(6, position.Setup.Pieces.Count);
    }
}
