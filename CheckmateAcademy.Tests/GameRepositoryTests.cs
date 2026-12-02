
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Configuration;
using CheckmateAcademy.Infrastructure.Repositories;
using Xunit;

namespace CheckmateAcademy.Tests;

public class GameRepositoryTests
{
    [Fact]
    public async Task CreateGame_ShouldSaveGameToJson()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        var game = CreateGame(1);
        PlayOpening(game);

        await repository.CreateGameAsync(game, CancellationToken.None);

        var loadedGame = await repository.GetGameByIdAsync(
            1,
            CancellationToken.None);

        Assert.NotNull(loadedGame);
        Assert.Equal(game.Id, loadedGame.Id);
        Assert.Equal(game.UserId, loadedGame.UserId);
        Assert.Equal(game.BotId, loadedGame.BotId);
        Assert.Equal(game.Moves.Count, loadedGame.Moves.Count);
    }

    [Fact]
    public async Task GetGameById_ShouldRestoreGameMovesAndBoard()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        var game = CreateGame(1);
        PlayOpening(game);

        await repository.CreateGameAsync(game, CancellationToken.None);

        var restoredGame = await repository.GetGameByIdAsync(
            1,
            CancellationToken.None);

        Assert.NotNull(restoredGame);
        Assert.Equal(3, restoredGame.Moves.Count);
        Assert.Equal(game.ChessBoard.Pieces.Count, restoredGame.ChessBoard.Pieces.Count);
        Assert.Equal(game.Status, restoredGame.Status);
        Assert.Equal(
            game.ChessBoard.Position.SideToMove,
            restoredGame.ChessBoard.Position.SideToMove);
    }

    [Fact]
    public async Task GetAllGames_ShouldReturnAllSavedGames()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        await repository.CreateGameAsync(
            CreateGame(1),
            CancellationToken.None);

        await repository.CreateGameAsync(
            CreateGame(2),
            CancellationToken.None);

        await repository.CreateGameAsync(
            CreateGame(3),
            CancellationToken.None);

        var games = await repository.GetAllGamesAsync(
            CancellationToken.None);

        Assert.Equal(3, games.Count);
        Assert.Contains(games, game => game.Id == 1);
        Assert.Contains(games, game => game.Id == 2);
        Assert.Contains(games, game => game.Id == 3);
    }

    [Fact]
    public async Task UpdateGame_ShouldSaveUpdatedGame()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        var game = CreateGame(1);

        await repository.CreateGameAsync(game, CancellationToken.None);

        PlayOpening(game);

        await repository.UpdateGameAsync(game, CancellationToken.None);

        var updatedGame = await repository.GetGameByIdAsync(
            1,
            CancellationToken.None);

        Assert.NotNull(updatedGame);
        Assert.Equal(3, updatedGame.Moves.Count);
    }

    [Fact]
    public async Task DeleteGame_ShouldRemoveGameFromStorage()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        await repository.CreateGameAsync(
            CreateGame(1),
            CancellationToken.None);

        await repository.DeleteGameAsync(1, CancellationToken.None);

        var game = await repository.GetGameByIdAsync(
            1,
            CancellationToken.None);

        Assert.Null(game);
    }

    [Fact]
    public async Task GetNextId_ShouldReturnOneWhenStorageIsEmpty()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        var nextId = await repository.GetNextIdAsync(
            CancellationToken.None);

        Assert.Equal(1, nextId);
    }

    [Fact]
    public async Task GetNextId_ShouldReturnNextAvailableId()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        await repository.CreateGameAsync(
            CreateGame(2),
            CancellationToken.None);

        await repository.CreateGameAsync(
            CreateGame(5),
            CancellationToken.None);

        var nextId = await repository.GetNextIdAsync(
            CancellationToken.None);

        Assert.Equal(6, nextId);
    }

    [Fact]
    public async Task GetAllGames_ShouldCreateEmptyJsonFileWhenItDoesNotExist()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        Assert.False(File.Exists(storage.GamesFilePath));

        var games = await repository.GetAllGamesAsync(
            CancellationToken.None);

        Assert.Empty(games);
        Assert.True(File.Exists(storage.GamesFilePath));
    }

    [Fact]
    public async Task DeleteGame_ShouldThrowWhenGameDoesNotExist()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.DeleteGameAsync(100, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateGame_ShouldThrowWhenGameDoesNotExist()
    {
        using var storage = new TemporaryStorage();
        var repository = CreateRepository(storage);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.UpdateGameAsync(
                CreateGame(100),
                CancellationToken.None));
    }

    private static GameRepository CreateRepository(TemporaryStorage storage)
    {
        return new GameRepository(
            new StorageOptions(storage.DirectoryPath));
    }

    private static Game CreateGame(int id)
    {
        return new Game(id, 1, 1);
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

    private sealed class TemporaryStorage : IDisposable
    {
        public string DirectoryPath { get; } =
            Path.Combine(
                Path.GetTempPath(),
                "CheckmateAcademy.Tests",
                Guid.NewGuid().ToString("N"));

        public string GamesFilePath =>
            Path.Combine(DirectoryPath, "games.json");

        public void Dispose()
        {
            if (Directory.Exists(DirectoryPath))
                Directory.Delete(DirectoryPath, true);
        }
    }
}
