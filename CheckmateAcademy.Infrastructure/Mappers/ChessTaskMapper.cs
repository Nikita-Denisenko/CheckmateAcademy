
using System.Text;
using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;
using CheckmateAcademy.Infrastructure.Converters.Chess;

namespace CheckmateAcademy.Infrastructure.Mappers
{
    public static class ChessTaskMapper
    {
        public static ChessTaskData ToData(ChessTask task)
        {
            ArgumentNullException.ThrowIfNull(task);

            var board = CreateBoard(task.StartPosition);

            var fenPosition = new FenPosition(
                board.CreateSetup(),
                board.Position.SideToMove,
                FormatCastlingRights(board.Position.CastlingRights),
                board.Position.EnPassantTarget,
                board.Position.HalfmoveClock,
                board.Position.FullmoveNumber);

            var solution = new List<string>();

            foreach (var solutionMove in task.Solution)
            {
                var move = board.GetLegalMoves().SingleOrDefault(candidate =>
                    candidate.From == solutionMove.From &&
                    candidate.To == solutionMove.To &&
                    candidate.Type == solutionMove.Type &&
                    candidate.Promotion == solutionMove.Promotion);

                if (move is null)
                {
                    throw new InvalidOperationException(
                        $"Solution move from {solutionMove.From} to {solutionMove.To} is not legal.");
                }

                var nextBoard = CreateBoard(board);
                nextBoard.MakeMove(move);

                string? suffix = null;

                if (nextBoard.IsKingInCheck(nextBoard.Position.SideToMove))
                {
                    suffix = nextBoard.IsCheckmate(nextBoard.Position.SideToMove)
                        ? "#"
                        : "+";
                }

                solution.Add(SanConverter.ToSan(move, board, suffix));
                board.MakeMove(move);
            }

            return new ChessTaskData
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Fen = FenConverter.ToFen(fenPosition),
                Solution = solution,
                CategoryId = task.CategoryId
            };
        }

        public static ChessTask ToDomain(ChessTaskData data)
        {
            ArgumentNullException.ThrowIfNull(data);

            var fenPosition = FenConverter.FromFen(data.Fen);

            var position = new ChessPosition(
                fenPosition.SideToMove,
                ParseCastlingRights(fenPosition.CastlingAvailability),
                fenPosition.EnPassantTarget,
                fenPosition.HalfmoveClock,
                fenPosition.FullmoveNumber);

            var startBoard = new ChessBoard(
                fenPosition.Setup,
                position);

            var board = CreateBoard(startBoard);
            var solution = new List<ExerciseSolutionMove>();

            foreach (var san in data.Solution)
            {
                var move = SanParser.Parse(san, board);

                solution.Add(new ExerciseSolutionMove
                {
                    From = move.From,
                    To = move.To,
                    Type = move.Type,
                    Promotion = move.Promotion
                });

                board.MakeMove(move);
            }

            return new ChessTask(
                data.Id,
                data.Title,
                data.Description,
                startBoard,
                solution,
                data.CategoryId);
        }

        private static ChessBoard CreateBoard(ChessBoard board)
        {
            return new ChessBoard(
                board.CreateSetup(),
                board.Position);
        }

        private static CastlingRights ParseCastlingRights(string value)
        {
            if (value == "-")
                return CastlingRights.None;

            var rights = CastlingRights.None;

            if (value.Contains('K'))
                rights |= CastlingRights.WhiteKingSide;

            if (value.Contains('Q'))
                rights |= CastlingRights.WhiteQueenSide;

            if (value.Contains('k'))
                rights |= CastlingRights.BlackKingSide;

            if (value.Contains('q'))
                rights |= CastlingRights.BlackQueenSide;

            return rights;
        }

        private static string FormatCastlingRights(CastlingRights rights)
        {
            if (rights == CastlingRights.None)
                return "-";

            var result = new StringBuilder();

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
    }
}

