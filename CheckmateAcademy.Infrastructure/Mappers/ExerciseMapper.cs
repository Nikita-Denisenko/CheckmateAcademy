using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Infrastructure.Mappers;

public static class ExerciseMapper
{
    public static ExerciseData ToData(
        Exercise exercise,
        IFenConverter fenConverter,
        ISanConverter sanConverter)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        ArgumentNullException.ThrowIfNull(fenConverter);
        ArgumentNullException.ThrowIfNull(sanConverter);

        var board = new ChessBoard(exercise.StartPosition);

        var fenPosition = new FenPosition(
            board.CreateSetup(),
            board.Position.SideToMove,
            ToCastlingAvailability(board.Position.CastlingRights),
            board.Position.EnPassantTarget,
            board.Position.HalfmoveClock,
            board.Position.FullmoveNumber);

        var solution = new List<string>();

        foreach (var solutionMove in exercise.Solution)
        {
            var move = board.GetLegalMoves().FirstOrDefault(candidate =>
                candidate.From == solutionMove.From &&
                candidate.To == solutionMove.To &&
                candidate.Type == solutionMove.Type &&
                candidate.Promotion == solutionMove.Promotion);

            if (move is null)
                throw new InvalidOperationException(
                    $"Invalid exercise solution move: {solutionMove.From} - {solutionMove.To}.");

            solution.Add(sanConverter.ToSan(move, board));
            board.MakeMove(move);
        }

        return new ExerciseData
        {
            Id = exercise.Id,
            Title = exercise.Title,
            Description = exercise.Description,
            Fen = fenConverter.ToFen(fenPosition),
            Solution = solution,
            Points = exercise.Points
        };
    }

    public static Exercise ToDomain(
        ExerciseData data,
        IFenConverter fenConverter,
        ISanParser sanParser)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(fenConverter);
        ArgumentNullException.ThrowIfNull(sanParser);

        var fenPosition = fenConverter.FromFen(data.Fen);
        var board = CreateBoard(fenPosition);

        var solution = new List<ExerciseSolutionMove>();

        foreach (var san in data.Solution)
        {
            var move = sanParser.Parse(san, board);

            solution.Add(new ExerciseSolutionMove
            {
                From = move.From,
                To = move.To,
                Type = move.Type,
                Promotion = move.Promotion
            });

            board.MakeMove(move);
        }

        return new Exercise(
            data.Id,
            data.Title,
            data.Description,
            fenPosition.Setup,
            solution,
            data.Points);
    }

    private static ChessBoard CreateBoard(FenPosition position)
    {
        return new ChessBoard(
            position.Setup,
            new ChessPosition(
                position.SideToMove,
                ParseCastlingAvailability(position.CastlingAvailability),
                position.EnPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber));
    }

    private static string ToCastlingAvailability(CastlingRights rights)
    {
        var result = string.Empty;

        if (rights.HasFlag(CastlingRights.WhiteKingSide)) result += "K";
        if (rights.HasFlag(CastlingRights.WhiteQueenSide)) result += "Q";
        if (rights.HasFlag(CastlingRights.BlackKingSide)) result += "k";
        if (rights.HasFlag(CastlingRights.BlackQueenSide)) result += "q";

        return result.Length == 0 ? "-" : result;
    }

    private static CastlingRights ParseCastlingAvailability(string availability)
    {
        if (availability == "-") return CastlingRights.None;

        var rights = CastlingRights.None;

        if (availability.Contains('K')) rights |= CastlingRights.WhiteKingSide;
        if (availability.Contains('Q')) rights |= CastlingRights.WhiteQueenSide;
        if (availability.Contains('k')) rights |= CastlingRights.BlackKingSide;
        if (availability.Contains('q')) rights |= CastlingRights.BlackQueenSide;

        return rights;
    }
}