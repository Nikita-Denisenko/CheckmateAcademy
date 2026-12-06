
using CheckmateAcademy.Application.DTOs.Requests.Studies;
using CheckmateAcademy.Application.DTOs.Responses.Studies;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;
using System.Globalization;

namespace CheckmateAcademy.Application.Services
{
    public class StudyService : IStudyService
    {
        private readonly IStudyRepository _studyRepository;
        private readonly ICurrentUserService _currentUserService;

        public StudyService(
            IStudyRepository studyRepository,
            ICurrentUserService currentUserService)
        {
            _studyRepository = studyRepository;
            _currentUserService = currentUserService;
        }

        public async Task<IReadOnlyList<StudyListItemResponse>> GetStudiesAsync(
            GetStudiesRequest request,
            CancellationToken ct)
        {
            int userId = GetCurrentUserId();
            List<Study> studies = await _studyRepository.GetAllStudiesAsync(ct);

            return studies
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.Id)
                .Select(x => new StudyListItemResponse(
                    x.Id,
                    x.Name,
                    x.Description,
                    x.Chapters.Count))
                .ToList();
        }

        public async Task<StudyResponse> GetStudyAsync(
            GetStudyRequest request,
            CancellationToken ct)
        {
            Study study = await GetOwnedStudyAsync(request.StudyId, ct);
            return MapStudy(study);
        }

        public async Task<StudyResponse> CreateStudyAsync(
            CreateStudyRequest request,
            CancellationToken ct)
        {
            int userId = GetCurrentUserId();
            int id = await _studyRepository.GetNextIdAsync(ct);

            StudyChapter firstChapter = new(
                1,
                "Глава 1",
                1,
                CreateDefaultPosition());

            Study study = new(
                id,
                userId,
                request.Name,
                request.Description,
                [firstChapter]);

            await _studyRepository.CreateStudyAsync(study, ct);

            return MapStudy(study);
        }

        public async Task UpdateStudyInfoAsync(
            UpdateStudyInfoRequest request,
            CancellationToken ct)
        {
            Study study = await GetOwnedStudyAsync(request.StudyId, ct);

            study.UpdateInfo(
                request.Name,
                request.Description);

            await _studyRepository.UpdateStudyAsync(study, ct);
        }

        public async Task DeleteStudyAsync(
            DeleteStudyRequest request,
            CancellationToken ct)
        {
            Study study = await GetOwnedStudyAsync(request.StudyId, ct);
            await _studyRepository.DeleteStudyAsync(study.Id, ct);
        }

        public async Task<StudyResponse> CreateStudyChapterAsync(
            CreateStudyChapterRequest request,
            CancellationToken ct)
        {
            Study study = await GetOwnedStudyAsync(request.StudyId, ct);

            int chapterId = study.Chapters.Count == 0
                ? 1
                : checked(study.Chapters.Max(x => x.Id) + 1);

            int order = study.Chapters.Count + 1;

            FenPosition initialPosition = request.InitialPosition is null
                ? CreateDefaultPosition()
                : CreatePosition(request.InitialPosition);

            StudyChapter chapter = new(
                chapterId,
                request.Title,
                order,
                initialPosition);

            study.AddChapter(chapter);

            await _studyRepository.UpdateStudyAsync(study, ct);

            return MapStudy(study);
        }

        public async Task UpdateStudyChapterInfoAsync(
            UpdateStudyChapterInfoRequest request,
            CancellationToken ct)
        {
            Study study = await GetOwnedStudyAsync(request.StudyId, ct);
            StudyChapter chapter = study.GetChapter(request.ChapterId);

            chapter.UpdateTitle(request.Title);

            await _studyRepository.UpdateStudyAsync(study, ct);
        }

        public async Task UpdateStudyChapterInitialPositionAsync(
            UpdateStudyChapterInitialPositionRequest request,
            CancellationToken ct)
        {
            Study study = await GetOwnedStudyAsync(request.StudyId, ct);
            StudyChapter chapter = study.GetChapter(request.ChapterId);

            chapter.UpdateInitialPosition(
                CreatePosition(request.InitialPosition));

            await _studyRepository.UpdateStudyAsync(study, ct);
        }

        public async Task DeleteStudyChapterAsync(
            DeleteStudyChapterRequest request,
            CancellationToken ct)
        {
            Study study = await GetOwnedStudyAsync(request.StudyId, ct);

            study.RemoveChapter(request.ChapterId);

            await _studyRepository.UpdateStudyAsync(study, ct);
        }

        public async Task<StudyResponse> MakeMoveAsync(
            MakeStudyMoveRequest request,
            CancellationToken ct)
        {
            Study study = await GetOwnedStudyAsync(request.StudyId, ct);
            StudyChapter chapter = study.GetChapter(request.ChapterId);

            StudyMoveNode? parentNode = null;

            if (request.ParentNodeId.HasValue)
            {
                parentNode = chapter.FindNode(request.ParentNodeId.Value);

                if (parentNode is null)
                {
                    throw new InvalidOperationException(
                        "The parent move node was not found.");
                }
            }

            IReadOnlyList<StudyMoveNode> path = request.ParentNodeId.HasValue
                ? chapter.GetPathToNode(request.ParentNodeId.Value)
                : [];

            List<Move> previousMoves = path
                .Select(x => ToDomainMove(x.Move))
                .ToList();

            chapter.RestoreBoard(previousMoves);

            Move requestedMove = new(
                new BoardPosition(request.FromRow, request.FromColumn),
                new BoardPosition(request.ToRow, request.ToColumn),
                request.Type,
                request.Promotion);

            Move? legalMove = chapter.ChessBoard
                .GetLegalMoves()
                .FirstOrDefault(x => x == requestedMove);

            if (legalMove is null)
            {
                throw new InvalidOperationException(
                    "The requested move is not legal in the current position.");
            }

            IReadOnlyCollection<StudyMoveNode> candidates = parentNode is not null
                ? parentNode.NextMoves
                : chapter.Moves;

            StudyMoveNode? existingNode = candidates.FirstOrDefault(node =>
                node.Move.From == legalMove.From &&
                node.Move.To == legalMove.To &&
                node.Move.Type == legalMove.Type &&
                node.Move.Promotion == legalMove.Promotion);

            if (existingNode is not null)
            {
                IReadOnlyList<StudyMoveNode> existingPath =
                    chapter.GetPathToNode(existingNode.Id);

                chapter.RestoreBoard(
                    existingPath.Select(x => ToDomainMove(x.Move)));

                return MapStudy(study);
            }

            string notation = CreateNotation(chapter.ChessBoard, legalMove);

            chapter.ChessBoard.MakeMove(legalMove);

            StudyMove studyMove = new(
                legalMove.From,
                legalMove.To,
                legalMove.Type,
                notation,
                NormalizeComment(request.Comment),
                legalMove.Promotion);

            StudyMoveNode node = new(
                chapter.GetNextMoveNodeId(),
                studyMove);

            chapter.AddMoveNode(node, request.ParentNodeId);

            await _studyRepository.UpdateStudyAsync(study, ct);

            return MapStudy(study);
        }

        public async Task<StudyResponse> DeleteMoveBranchAsync(
            DeleteStudyMoveBranchRequest request,
            CancellationToken ct)
        {
            Study study = await GetOwnedStudyAsync(request.StudyId, ct);
            StudyChapter chapter = study.GetChapter(request.ChapterId);

            chapter.RemoveMoveBranch(request.NodeId);

            await _studyRepository.UpdateStudyAsync(study, ct);

            return MapStudy(study);
        }

        private async Task<Study> GetOwnedStudyAsync(
            int studyId,
            CancellationToken ct)
        {
            if (studyId <= 0)
                throw new ArgumentOutOfRangeException(nameof(studyId));

            int userId = GetCurrentUserId();

            Study? study = await _studyRepository.GetStudyByIdAsync(
                studyId,
                ct);

            if (study is null || study.UserId != userId)
                throw new InvalidOperationException("Study not found.");

            return study;
        }

        private int GetCurrentUserId()
        {
            if (!_currentUserService.IsAuthenticated ||
                !_currentUserService.UserId.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "Authentication is required.");
            }

            return _currentUserService.UserId.Value;
        }

        private static FenPosition CreateDefaultPosition()
        {
            ChessBoard board = new();

            return new FenPosition(
                board.CreateSetup(),
                Color.White,
                "KQkq",
                null,
                0,
                1);
        }

        private static FenPosition CreatePosition(FenPositionRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (request.Pieces is null)
            {
                throw new ArgumentException(
                    "Piece setup is required.",
                    nameof(request));
            }

            BoardPosition? enPassantTarget = null;

            if (request.EnPassantRow.HasValue &&
                request.EnPassantColumn.HasValue)
            {
                enPassantTarget = new BoardPosition(
                    request.EnPassantRow.Value,
                    request.EnPassantColumn.Value);
            }
            else if (request.EnPassantRow.HasValue ||
                     request.EnPassantColumn.HasValue)
            {
                throw new ArgumentException(
                    "Both en passant coordinates must be specified.");
            }

            IEnumerable<PieceSetup> pieces = request.Pieces.Select(x =>
                new PieceSetup
                {
                    Type = x.Type,
                    Color = x.Color,
                    Position = new BoardPosition(x.Row, x.Column),
                    HasMoved = x.HasMoved
                });

            return new FenPosition(
                new ChessBoardSetup(pieces),
                request.SideToMove,
                request.CastlingAvailability,
                enPassantTarget,
                request.HalfmoveClock,
                request.FullmoveNumber);
        }

        private static Move ToDomainMove(StudyMove move)
        {
            return new Move(
                move.From,
                move.To,
                move.Type,
                move.Promotion);
        }

        private static string CreateNotation(
            ChessBoard board,
            Move move)
        {
            Piece? movingPiece = board.GetPieceAt(move.From);

            if (movingPiece is null)
            {
                throw new InvalidOperationException(
                    "The moving piece was not found.");
            }

            if (move.Type == MoveType.Castling)
            {
                return move.To.Column > move.From.Column
                    ? "O-O"
                    : "O-O-O";
            }

            IReadOnlyList<Move> legalMoves = board.GetLegalMoves();

            Piece? capturedPiece = board.GetPieceAt(move.To);

            bool isCapture = capturedPiece is not null ||
                             move.Type == MoveType.EnPassant;

            string notation = movingPiece switch
            {
                Knight => "N",
                Bishop => "B",
                Rook => "R",
                Queen => "Q",
                King => "K",
                Pawn => string.Empty,
                _ => string.Empty
            };

            if (movingPiece is Pawn)
            {
                if (isCapture)
                {
                    notation += (char)('a' + move.From.Column - 1);
                }
            }
            else
            {
                Type movingPieceType = movingPiece.GetType();

                List<Move> competingMoves = legalMoves
                    .Where(candidate =>
                        candidate.From != move.From)
                    .Where(candidate =>
                        candidate.To == move.To)
                    .Where(candidate =>
                    {
                        Piece? piece = board.GetPieceAt(candidate.From);

                        return piece is not null &&
                               piece.GetType() == movingPieceType;
                    })
                    .ToList();

                if (competingMoves.Count > 0)
                {
                    bool sameFile = competingMoves.Any(candidate =>
                        candidate.From.Column == move.From.Column);

                    bool sameRank = competingMoves.Any(candidate =>
                        candidate.From.Row == move.From.Row);

                    if (!sameFile)
                    {
                        notation += (char)('a' + move.From.Column - 1);
                    }
                    else if (!sameRank)
                    {
                        notation += (9 - move.From.Row).ToString(
                            CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        notation += (char)('a' + move.From.Column - 1);
                        notation += (9 - move.From.Row).ToString(
                            CultureInfo.InvariantCulture);
                    }
                }
            }

            if (isCapture)
                notation += "x";

            notation += $"{(char)('a' + move.To.Column - 1)}{9 - move.To.Row}";

            if (move.Promotion.HasValue)
            {
                notation += move.Promotion.Value switch
                {
                    PieceType.Knight => "=N",
                    PieceType.Bishop => "=B",
                    PieceType.Rook => "=R",
                    PieceType.Queen => "=Q",
                    _ => string.Empty
                };
            }

            ChessBoard simulation = new(
                board.CreateSetup(),
                board.Position);

            simulation.MakeMove(move);

            Color opponent = simulation.Position.SideToMove;

            if (simulation.IsCheckmate(opponent))
            {
                notation += "#";
            }
            else if (simulation.IsKingInCheck(opponent))
            {
                notation += "+";
            }

            return notation;
        }

        private static string? NormalizeComment(string? comment)
        {
            return string.IsNullOrWhiteSpace(comment)
                ? null
                : comment.Trim();
        }

        private static StudyResponse MapStudy(Study study)
        {
            return new StudyResponse(
                study.Id,
                study.Name,
                study.Description,
                study.Chapters
                    .OrderBy(x => x.Order)
                    .Select(MapChapter)
                    .ToList());
        }

        private static StudyChapterResponse MapChapter(StudyChapter chapter)
        {
            return new StudyChapterResponse(
                chapter.Id,
                chapter.Title,
                chapter.Order,
                MapFenPosition(chapter.InitialPosition),
                MapBoard(chapter.ChessBoard),
                chapter.Moves.Select(MapMoveNode).ToList());
        }

        private static FenPositionResponse MapFenPosition(FenPosition position)
        {
            return new FenPositionResponse(
                new ChessBoardResponse(
                    position.Setup.Pieces.Select(MapPiece).ToList(),
                    position.SideToMove,
                    MapCastlingRights(position.CastlingAvailability),
                    position.EnPassantTarget?.Row,
                    position.EnPassantTarget?.Column,
                    position.HalfmoveClock,
                    position.FullmoveNumber),
                position.SideToMove,
                position.CastlingAvailability,
                position.EnPassantTarget?.Row,
                position.EnPassantTarget?.Column,
                position.HalfmoveClock,
                position.FullmoveNumber);
        }

        private static ChessBoardResponse MapBoard(ChessBoard board)
        {
            var position = board.Position;
            var setup = board.CreateSetup();

            return new ChessBoardResponse(
                setup.Pieces.Select(MapPiece).ToList(),
                position.SideToMove,
                position.CastlingRights,
                position.EnPassantTarget?.Row,
                position.EnPassantTarget?.Column,
                position.HalfmoveClock,
                position.FullmoveNumber);
        }

        private static PieceSetupResponse MapPiece(PieceSetup piece)
        {
            return new PieceSetupResponse(
                piece.Type,
                piece.Color,
                piece.Position.Row,
                piece.Position.Column,
                piece.HasMoved);
        }

        private static StudyMoveNodeResponse MapMoveNode(StudyMoveNode node)
        {
            return new StudyMoveNodeResponse(
                node.Id,
                new StudyMoveResponse(
                    node.Move.From.Row,
                    node.Move.From.Column,
                    node.Move.To.Row,
                    node.Move.To.Column,
                    node.Move.Type,
                    node.Move.Promotion,
                    node.Move.Notation,
                    node.Move.Comment),
                node.NextMoves.Select(MapMoveNode).ToList());
        }

        private static CastlingRights MapCastlingRights(string availability)
        {
            CastlingRights rights = CastlingRights.None;

            if (availability.Contains('K'))
                rights |= CastlingRights.WhiteKingSide;

            if (availability.Contains('Q'))
                rights |= CastlingRights.WhiteQueenSide;

            if (availability.Contains('k'))
                rights |= CastlingRights.BlackKingSide;

            if (availability.Contains('q'))
                rights |= CastlingRights.BlackQueenSide;

            return rights;
        }
    }
}
