using CheckmateAcademy.Application.DTOs.Requests.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.Services;

public sealed class ChessAnalysisService : IChessAnalysisService
{
    private readonly IChessEngine _chessEngine;
    private readonly IFenConverter _fenConverter;
    private readonly IGameRepository _gameRepository;

    public ChessAnalysisService(
        IChessEngine chessEngine,
        IFenConverter fenConverter,
        IGameRepository gameRepository)
    {
        _chessEngine = chessEngine;
        _fenConverter = fenConverter;
        _gameRepository = gameRepository;
    }

    public async Task<ChessEngineAnalysis> AnalyzePositionAsync(
        AnalyzePositionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateDepth(request.Depth);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Fen);

        cancellationToken.ThrowIfCancellationRequested();

        return await _chessEngine.AnalyzeAsync(
            request.Fen,
            request.Depth,
            cancellationToken);
    }

    public async IAsyncEnumerable<ChessAnalysisUpdate>
        AnalyzePositionContinuouslyAsync(
            AnalyzePositionRequest request,
            int multiPv = 3,
            [System.Runtime.CompilerServices.EnumeratorCancellation]
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Fen);

        if (multiPv < 1 || multiPv > 10)
            throw new ArgumentOutOfRangeException(nameof(multiPv));

        cancellationToken.ThrowIfCancellationRequested();

        await foreach (var update in _chessEngine.AnalyzeContinuouslyAsync(
                           request.Fen,
                           multiPv,
                           cancellationToken))
        {
            yield return update;
        }
    }

    public async Task<ChessGameAnalysisResponse> AnalyzeGameAsync(
        AnalyzeGameRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.GameId <= 0)
            throw new ArgumentOutOfRangeException(nameof(request.GameId));

        ValidateDepth(request.Depth);
        cancellationToken.ThrowIfCancellationRequested();

        var sourceGame = await _gameRepository.GetGameByIdAsync(
            request.GameId,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        if (sourceGame is null)
        {
            throw new KeyNotFoundException(
                $"Game with ID {request.GameId} was not found.");
        }

        var replayGame = new Game(
            sourceGame.Id,
            sourceGame.UserId,
            sourceGame.BotId,
            sourceGame.InitialPosition);

        var positions = new List<ChessPositionAnalysisResponse>();

        var initialFen = CreateFen(replayGame.ChessBoard);

        var initialAnalysis = await _chessEngine.AnalyzeAsync(
            initialFen,
            request.Depth,
            cancellationToken);

        positions.Add(new ChessPositionAnalysisResponse(
            0,
            initialFen,
            null,
            initialAnalysis));

        int ply = 0;

        foreach (var move in sourceGame.Moves)
        {
            cancellationToken.ThrowIfCancellationRequested();

            replayGame.MakeMove(move);
            ply++;

            var fen = CreateFen(replayGame.ChessBoard);

            var analysis = await _chessEngine.AnalyzeAsync(
                fen,
                request.Depth,
                cancellationToken);

            positions.Add(new ChessPositionAnalysisResponse(
                ply,
                fen,
                ToUciMove(move),
                analysis));
        }

        return new ChessGameAnalysisResponse(
            sourceGame.Id,
            positions);
    }

    private string CreateFen(
        CheckmateAcademy.Domain.Entities.Chess.ChessBoard board)
    {
        var position = board.Position;

        var fenPosition = new FenPosition(
            board.CreateSetup(),
            position.SideToMove,
            GetCastlingAvailability(position.CastlingRights),
            position.EnPassantTarget,
            position.HalfmoveClock,
            position.FullmoveNumber);

        return _fenConverter.ToFen(fenPosition);
    }

    private static string GetCastlingAvailability(CastlingRights rights)
    {
        if (rights == CastlingRights.None)
            return "-";

        var result = new System.Text.StringBuilder();

        if (rights.HasFlag(CastlingRights.WhiteKingSide))
            result.Append('K');

        if (rights.HasFlag(CastlingRights.WhiteQueenSide))
            result.Append('Q');

        if (rights.HasFlag(CastlingRights.BlackKingSide))
            result.Append('k');

        if (rights.HasFlag(CastlingRights.BlackQueenSide))
            result.Append('q');

        return result.ToString();
    }

    private static string ToUciMove(Move move)
    {
        var result = ToUciSquare(move.From) + ToUciSquare(move.To);

        if (move.Promotion.HasValue)
        {
            result += move.Promotion.Value switch
            {
                PieceType.Queen => "q",
                PieceType.Rook => "r",
                PieceType.Bishop => "b",
                PieceType.Knight => "n",
                _ => throw new ArgumentOutOfRangeException(
                    nameof(move.Promotion))
            };
        }

        return result;
    }

    private static string ToUciSquare(BoardPosition position)
    {
        char file = (char)('a' + position.Column - 1);
        char rank = (char)('0' + 9 - position.Row);

        return $"{file}{rank}";
    }

    private static void ValidateDepth(int depth)
    {
        if (depth < 1 || depth > 50)
        {
            throw new ArgumentOutOfRangeException(
                nameof(depth),
                "Analysis depth must be between 1 and 50.");
        }
    }
}