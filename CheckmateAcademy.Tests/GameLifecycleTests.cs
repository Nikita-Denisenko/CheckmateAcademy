
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.Exceptions;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;
using Xunit;

namespace CheckmateAcademy.Tests;

public class GameLifecycleTests
{
    [Fact]
    public void MakeMove_ShouldUpdateMovesAndBoard()
    {
        var game = new Game(1, 1, 1);

        var move = new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5));

        game.MakeMove(move);

        Assert.Single(game.Moves);
        Assert.Equal(move, game.Moves.First());
        Assert.Equal(Color.Black, game.ChessBoard.Position.SideToMove);
        Assert.Equal(GameStatus.InProgress, game.Status);
        Assert.False(game.IsFinished);
        Assert.True(game.CanUndo);
    }

    [Fact]
    public void UndoLastMove_ShouldRestorePreviousGameState()
    {
        var game = new Game(1, 1, 1);

        game.MakeMove(new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5)));

        game.MakeMove(new Move(
            new BoardPosition(2, 5),
            new BoardPosition(4, 5)));

        game.UndoLastMove();

        Assert.Single(game.Moves);
        Assert.Equal(Color.Black, game.ChessBoard.Position.SideToMove);
        Assert.Equal(GameStatus.InProgress, game.Status);
        Assert.True(game.CanUndo);
    }

    [Fact]
    public void Restart_ShouldRestoreInitialGameState()
    {
        var game = new Game(1, 1, 1);

        game.MakeMove(new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5)));

        game.MakeMove(new Move(
            new BoardPosition(2, 5),
            new BoardPosition(4, 5)));

        game.Restart();

        Assert.Empty(game.Moves);
        Assert.False(game.CanUndo);
        Assert.Equal(GameStatus.InProgress, game.Status);
        Assert.Null(game.Winner);
        Assert.Equal(Color.White, game.ChessBoard.Position.SideToMove);
        Assert.Equal(0, game.ChessBoard.Position.HalfmoveClock);
        Assert.Equal(1, game.ChessBoard.Position.FullmoveNumber);
    }

    [Fact]
    public void MakeMove_WhenMoveResultsInCheckmate_ShouldFinishGame()
    {
        var game = CreateGameFromFen(
            "7k/8/5KQ1/8/8/8/8/8 w - - 0 1");

        var move = new Move(
            new BoardPosition(3, 7),
            new BoardPosition(2, 7));

        game.MakeMove(move);

        Assert.Equal(GameStatus.WhiteWon, game.Status);
        Assert.Equal(Color.White, game.Winner);
        Assert.True(game.IsFinished);
    }

    [Fact]
    public void MakeMove_AfterGameFinished_ShouldThrow()
    {
        var game = CreateGameFromFen(
            "7k/8/5KQ1/8/8/8/8/8 w - - 0 1");

        game.MakeMove(new Move(
            new BoardPosition(3, 7),
            new BoardPosition(2, 7)));

        Assert.Throws<DomainException>(() =>
            game.MakeMove(new Move(
                new BoardPosition(1, 8),
                new BoardPosition(1, 7))));
    }

    [Fact]
    public void UndoLastMove_AfterCheckmate_ShouldRestoreGame()
    {
        var game = CreateGameFromFen(
            "7k/8/5KQ1/8/8/8/8/8 w - - 0 1");

        game.MakeMove(new Move(
            new BoardPosition(3, 7),
            new BoardPosition(2, 7)));

        game.UndoLastMove();

        Assert.Equal(GameStatus.InProgress, game.Status);
        Assert.Null(game.Winner);
        Assert.False(game.IsFinished);
        Assert.Empty(game.Moves);
    }

    [Fact]
    public void MakeMove_WithInsufficientMaterial_ShouldEndInDraw()
    {
        var game = CreateGameFromFen(
            "4k3/8/8/8/8/8/8/4K3 w - - 0 1");

        game.MakeMove(new Move(
            new BoardPosition(8, 5),
            new BoardPosition(8, 4)));

        Assert.Equal(GameStatus.Draw, game.Status);
        Assert.Null(game.Winner);
        Assert.True(game.IsFinished);
    }

    [Fact]
    public void ThreefoldRepetition_ShouldAllowDrawClaim()
    {
        var game = new Game(1, 1, 1);

        for (var i = 0; i < 2; i++)
        {
            game.MakeMove(new Move(
                new BoardPosition(8, 7),
                new BoardPosition(6, 6)));

            game.MakeMove(new Move(
                new BoardPosition(1, 7),
                new BoardPosition(3, 6)));

            game.MakeMove(new Move(
                new BoardPosition(6, 6),
                new BoardPosition(8, 7)));

            game.MakeMove(new Move(
                new BoardPosition(3, 6),
                new BoardPosition(1, 7)));
        }

        Assert.True(game.CanClaimDrawByThreefoldRepetition);

        game.ClaimDrawByThreefoldRepetition();

        Assert.Equal(GameStatus.Draw, game.Status);
        Assert.Null(game.Winner);
        Assert.True(game.IsFinished);
    }

    [Fact]
    public void FiftyMoveRule_ShouldAllowDrawClaim()
    {
        var game = CreateGameFromFen(
            "4k3/8/8/8/8/8/8/R3K3 w - - 99 1");

        game.MakeMove(new Move(
            new BoardPosition(8, 1),
            new BoardPosition(7, 1)));

        Assert.True(game.CanClaimDrawByFiftyMoveRule);

        game.ClaimDrawByFiftyMoveRule();

        Assert.Equal(GameStatus.Draw, game.Status);
        Assert.Null(game.Winner);
    }

    [Fact]
    public void SeventyFiveMoveRule_ShouldAutomaticallyEndGame()
    {
        var game = CreateGameFromFen(
            "4k3/8/8/8/8/8/8/R3K3 w - - 149 1");

        game.MakeMove(new Move(
            new BoardPosition(8, 1),
            new BoardPosition(7, 1)));

        Assert.Equal(GameStatus.Draw, game.Status);
        Assert.Null(game.Winner);
        Assert.True(game.IsFinished);
    }

    [Fact]
    public void ClaimThreefoldRepetition_WithoutRepetition_ShouldThrow()
    {
        var game = new Game(1, 1, 1);

        Assert.False(game.CanClaimDrawByThreefoldRepetition);

        Assert.Throws<DomainException>(() =>
            game.ClaimDrawByThreefoldRepetition());
    }

    [Fact]
    public void ClaimFiftyMoveRule_BeforeOneHundredHalfmoves_ShouldThrow()
    {
        var game = new Game(1, 1, 1);

        Assert.False(game.CanClaimDrawByFiftyMoveRule);

        Assert.Throws<DomainException>(() =>
            game.ClaimDrawByFiftyMoveRule());
    }

    [Fact]
    public void UndoLastMove_WithoutMoves_ShouldThrow()
    {
        var game = new Game(1, 1, 1);

        Assert.Throws<DomainException>(() =>
            game.UndoLastMove());
    }

    private static Game CreateGameFromFen(string fen)
    {
        var position = FenConverter.FromFen(fen);

        var gamePosition = new FenPosition(
            position.Setup,
            position.SideToMove,
            position.CastlingAvailability,
            position.EnPassantTarget,
            position.HalfmoveClock,
            position.FullmoveNumber);

        return new Game(1, 1, 1, gamePosition);
    }
}
