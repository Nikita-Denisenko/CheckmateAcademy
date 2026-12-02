
using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Mappers;
using Xunit;

namespace CheckmateAcademy.Tests;

public class GameMapperTests
{
    [Fact]
    public void ToData_ShouldMapGameProperties()
    {
        var game = CreateGame();
        PlayOpening(game);

        var data = GameMapper.ToData(game);

        Assert.Equal(game.Id, data.Id);
        Assert.Equal(game.UserId, data.UserId);
        Assert.Equal(game.BotId, data.BotId);
        Assert.Equal(3, data.Moves.Count);
        Assert.Equal("*", data.Result);
        Assert.False(string.IsNullOrWhiteSpace(data.InitialFen));
    }

    [Fact]
    public void ToData_ShouldConvertMovesToSan()
    {
        var game = CreateGame();
        PlayOpening(game);

        var data = GameMapper.ToData(game);

        Assert.Equal(
            new[] { "e4", "e5", "Nf3" },
            data.Moves);
    }

    [Fact]
    public void ToDomain_ShouldRestoreGameProperties()
    {
        var game = CreateGame();
        PlayOpening(game);

        var data = GameMapper.ToData(game);

        var restoredGame = GameMapper.ToDomain(data);

        Assert.Equal(game.Id, restoredGame.Id);
        Assert.Equal(game.UserId, restoredGame.UserId);
        Assert.Equal(game.BotId, restoredGame.BotId);
        Assert.Equal(game.Moves.Count, restoredGame.Moves.Count);
    }

    [Fact]
    public void ToDomain_ShouldRestoreBoardAfterMoves()
    {
        var game = CreateGame();
        PlayOpening(game);

        var data = GameMapper.ToData(game);

        var restoredGame = GameMapper.ToDomain(data);

        Assert.Equal(
            game.ChessBoard.Position.SideToMove,
            restoredGame.ChessBoard.Position.SideToMove);

        Assert.Equal(
            game.ChessBoard.Pieces.Count,
            restoredGame.ChessBoard.Pieces.Count);

        Assert.Equal(
            game.ChessBoard.Position.HalfmoveClock,
            restoredGame.ChessBoard.Position.HalfmoveClock);

        Assert.Equal(
            game.ChessBoard.Position.FullmoveNumber,
            restoredGame.ChessBoard.Position.FullmoveNumber);
    }

    [Fact]
    public void ToData_ShouldReturnInitialPositionWhenGameHasNoMoves()
    {
        var game = CreateGame();

        var data = GameMapper.ToData(game);

        Assert.Empty(data.Moves);
        Assert.Equal("*", data.Result);
        Assert.NotEmpty(data.InitialFen);
    }

    [Fact]
    public void ToData_ShouldAddCheckmateSuffixToLastMove()
    {
        var game = CreateGame();

        game.MakeMove(new Move(
            new BoardPosition(7, 6),
            new BoardPosition(6, 6)));

        game.MakeMove(new Move(
            new BoardPosition(2, 5),
            new BoardPosition(4, 5)));

        game.MakeMove(new Move(
            new BoardPosition(7, 7),
            new BoardPosition(5, 7)));

        game.MakeMove(new Move(
            new BoardPosition(1, 4),
            new BoardPosition(5, 8)));

        var data = GameMapper.ToData(game);

        Assert.Equal("Qh4#", data.Moves[^1]);
        Assert.Equal("0-1", data.Result);
    }

    [Fact]
    public void ToDomain_ShouldRestoreCheckmateGame()
    {
        var game = CreateGame();

        game.MakeMove(new Move(
            new BoardPosition(7, 6),
            new BoardPosition(6, 6)));

        game.MakeMove(new Move(
            new BoardPosition(2, 5),
            new BoardPosition(4, 5)));

        game.MakeMove(new Move(
            new BoardPosition(7, 7),
            new BoardPosition(5, 7)));

        game.MakeMove(new Move(
            new BoardPosition(1, 4),
            new BoardPosition(5, 8)));

        var data = GameMapper.ToData(game);

        var restoredGame = GameMapper.ToDomain(data);

        Assert.True(restoredGame.IsFinished);
        Assert.Equal(game.Winner, restoredGame.Winner);
        Assert.Equal(game.Status, restoredGame.Status);
        Assert.Equal(4, restoredGame.Moves.Count);
    }

    [Fact]
    public void ToData_ShouldThrowWhenGameIsNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => GameMapper.ToData(null!));
    }

    [Fact]
    public void ToDomain_ShouldThrowWhenDataIsNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => GameMapper.ToDomain(null!));
    }

    private static Game CreateGame()
    {
        return new Game(1, 10, 20);
    }

    private static void PlayOpening(Game game)
    {
        game.MakeMove(new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5)));

        game.MakeMove(new Move(
            new BoardPosition(2, 5),
            new BoardPosition(4, 5)));

        game.MakeMove(new Move(
            new BoardPosition(8, 7),
            new BoardPosition(6, 6)));
    }
}
