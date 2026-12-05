
using CheckmateAcademy.Application.DTOs.Requests.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.ValueObjects.Game;
using System.Runtime.CompilerServices;
using Xunit;

namespace CheckmateAcademy.Tests.Services;

public class ChessAnalysisServiceTests
{
    [Fact]
    public async Task AnalyzePositionAsync_ShouldReturnEngineAnalysis()
    {
        var engine = new FakeChessEngine();
        var service = CreateService(engine: engine);

        var result = await service.AnalyzePositionAsync(
            new AnalyzePositionRequest("test-fen", 20));

        Assert.Equal("bestmove-1", result.BestMove);
        Assert.Equal(20, result.Depth);
        Assert.Equal("test-fen", engine.Requests[0].Fen);
        Assert.Equal(20, engine.Requests[0].Depth);
    }

    [Fact]
    public async Task AnalyzePositionAsync_ShouldThrow_WhenRequestIsNull()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.AnalyzePositionAsync(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public async Task AnalyzePositionAsync_ShouldThrow_WhenFenIsEmptyOrWhitespace(
        string fen)
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.AnalyzePositionAsync(
                new AnalyzePositionRequest(fen, 15)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task AnalyzePositionAsync_ShouldThrow_WhenDepthIsInvalid(
        int depth)
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.AnalyzePositionAsync(
                new AnalyzePositionRequest("test-fen", depth)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task AnalyzePositionAsync_ShouldAcceptBoundaryDepth(
        int depth)
    {
        var engine = new FakeChessEngine();
        var service = CreateService(engine: engine);

        await service.AnalyzePositionAsync(
            new AnalyzePositionRequest("test-fen", depth));

        Assert.Equal(depth, engine.Requests[0].Depth);
    }

    [Fact]
    public async Task AnalyzePositionAsync_ShouldPassCancellationTokenToEngine()
    {
        var engine = new FakeChessEngine();
        var service = CreateService(engine: engine);
        using var cts = new CancellationTokenSource();

        await service.AnalyzePositionAsync(
            new AnalyzePositionRequest("test-fen", 15),
            cts.Token);

        Assert.Equal(cts.Token, engine.Requests[0].CancellationToken);
    }

    [Fact]
    public async Task AnalyzeGameAsync_ShouldThrow_WhenRequestIsNull()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.AnalyzeGameAsync(null!));
    }

    [Fact]
    public async Task AnalyzeGameAsync_ShouldThrow_WhenGameDoesNotExist()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.AnalyzeGameAsync(
                new AnalyzeGameRequest(1)));
    }

    [Fact]
    public async Task AnalyzeGameAsync_ShouldAnalyzeInitialPositionAndEveryMove()
    {
        var game = CreateGameWithMoves();
        var engine = new FakeChessEngine();
        var converter = new FakeFenConverter();

        var service = CreateService(
            engine: engine,
            converter: converter,
            game: game);

        var result = await service.AnalyzeGameAsync(
            new AnalyzeGameRequest(game.Id, 18));

        Assert.Equal(game.Id, result.GameId);
        Assert.Equal(4, result.Positions.Count);
        Assert.Equal(4, engine.Requests.Count);
        Assert.Equal(4, converter.Positions.Count);

        Assert.Equal(0, result.Positions[0].Ply);
        Assert.Null(result.Positions[0].PlayedMove);

        Assert.Equal(1, result.Positions[1].Ply);
        Assert.Equal("e2e4", result.Positions[1].PlayedMove);

        Assert.Equal(2, result.Positions[2].Ply);
        Assert.Equal("e7e5", result.Positions[2].PlayedMove);

        Assert.Equal(3, result.Positions[3].Ply);
        Assert.Equal("g1f3", result.Positions[3].PlayedMove);

        Assert.All(engine.Requests, request =>
            Assert.Equal(18, request.Depth));
    }

    [Fact]
    public async Task AnalyzeGameAsync_ShouldAnalyzeInitialPosition_WhenGameHasNoMoves()
    {
        var game = new Game(1, 1, 1);
        var engine = new FakeChessEngine();
        var converter = new FakeFenConverter();

        var service = CreateService(
            engine: engine,
            converter: converter,
            game: game);

        var result = await service.AnalyzeGameAsync(
            new AnalyzeGameRequest(game.Id));

        var position = Assert.Single(result.Positions);

        Assert.Equal(0, position.Ply);
        Assert.Null(position.PlayedMove);
        Assert.Single(engine.Requests);
        Assert.Single(converter.Positions);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task AnalyzeGameAsync_ShouldThrow_WhenDepthIsInvalid(
        int depth)
    {
        var game = new Game(1, 1, 1);
        var service = CreateService(game: game);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.AnalyzeGameAsync(
                new AnalyzeGameRequest(game.Id, depth)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    public async Task AnalyzeGameAsync_ShouldAcceptBoundaryDepth(
        int depth)
    {
        var game = new Game(1, 1, 1);
        var engine = new FakeChessEngine();

        var service = CreateService(
            engine: engine,
            game: game);

        await service.AnalyzeGameAsync(
            new AnalyzeGameRequest(game.Id, depth));

        Assert.Equal(depth, engine.Requests[0].Depth);
    }

    [Fact]
    public async Task AnalyzeGameAsync_ShouldThrow_WhenGameIdIsInvalid()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.AnalyzeGameAsync(
                new AnalyzeGameRequest(0)));
    }

    [Fact]
    public async Task AnalyzeGameAsync_ShouldPassCancellationTokenToRepositoryAndEngine()
    {
        var game = new Game(1, 1, 1);
        var engine = new FakeChessEngine();
        var repository = new FakeGameRepository(game);

        var service = CreateService(
            engine: engine,
            repository: repository);

        using var cts = new CancellationTokenSource();

        await service.AnalyzeGameAsync(
            new AnalyzeGameRequest(game.Id),
            cts.Token);

        Assert.Equal(cts.Token, repository.LastCancellationToken);
        Assert.Equal(cts.Token, engine.Requests[0].CancellationToken);
    }

    private static ChessAnalysisService CreateService(
        FakeChessEngine? engine = null,
        FakeFenConverter? converter = null,
        FakeGameRepository? repository = null,
        Game? game = null)
    {
        return new ChessAnalysisService(
            engine ?? new FakeChessEngine(),
            converter ?? new FakeFenConverter(),
            repository ?? new FakeGameRepository(game));
    }

    private static Game CreateGameWithMoves()
    {
        var game = new Game(1, 1, 1);

        game.MakeMove(new Move(
            new BoardPosition(7, 5),
            new BoardPosition(5, 5)));

        game.MakeMove(new Move(
            new BoardPosition(2, 5),
            new BoardPosition(4, 5)));

        game.MakeMove(new Move(
            new BoardPosition(8, 7),
            new BoardPosition(6, 6)));

        return game;
    }

    private sealed class FakeChessEngine : IChessEngine
    {
        public List<(string Fen, int Depth, CancellationToken CancellationToken)> Requests { get; } = [];

        public Task<ChessEngineAnalysis> AnalyzeAsync(
            string fen,
            int depth = 15,
            CancellationToken cancellationToken = default)
        {
            Requests.Add((fen, depth, cancellationToken));

            var result = new ChessEngineAnalysis(
                $"bestmove-{Requests.Count}",
                25,
                null,
                depth,
                ["e2e4", "e7e5"]);

            return Task.FromResult(result);
        }

        public async IAsyncEnumerable<ChessAnalysisUpdate> AnalyzeContinuouslyAsync(
            string fen,
            int multiPv = 3,
            [EnumeratorCancellation]
            CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield break;
        }

        public Task<string> GetBestMoveForSkillAsync(string fen, int skillLevel, int thinkTimeMilliseconds, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    private sealed class FakeFenConverter : IFenConverter
    {
        public List<FenPosition> Positions { get; } = [];

        public string ToFen(FenPosition position)
        {
            Positions.Add(position);

            return $"fen-{Positions.Count}";
        }
    }

    private sealed class FakeGameRepository : IGameRepository
    {
        private readonly Game? _game;

        public CancellationToken LastCancellationToken { get; private set; }

        public FakeGameRepository(Game? game = null)
        {
            _game = game;
        }

        public Task<Game?> GetGameByIdAsync(
            int id,
            CancellationToken ct)
        {
            LastCancellationToken = ct;

            return Task.FromResult(
                _game?.Id == id ? _game : null);
        }

        public Task CreateGameAsync(Game game, CancellationToken ct)
            => throw new NotImplementedException();

        public Task<List<Game>> GetAllGamesAsync(CancellationToken ct)
            => throw new NotImplementedException();

        public Task UpdateGameAsync(Game game, CancellationToken ct)
            => throw new NotImplementedException();

        public Task DeleteGameAsync(int id, CancellationToken ct)
            => throw new NotImplementedException();

        public Task<int> GetNextIdAsync(CancellationToken ct)
            => throw new NotImplementedException();

        public Task<Game?> GetUnfinishedGameByUserAndBotAsync(int userId, int botId, CancellationToken ct)
        {
            throw new NotImplementedException();
        }
    }
}
