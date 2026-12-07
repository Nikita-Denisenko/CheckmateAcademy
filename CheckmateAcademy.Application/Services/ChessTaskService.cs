
using CheckmateAcademy.Application.DTOs.Requests.ChessTasks;
using CheckmateAcademy.Application.DTOs.Responses.ChessTasks;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.Services.ChessTasks
{
    public class ChessTaskService : IChessTaskService
    {
        private readonly IChessTaskRepository _chessTaskRepository;
        private readonly IChessTaskCategoryRepository _categoryRepository;
        private readonly IUserRepository _userRepository;
        private readonly IUserTaskProgressRepository _progressRepository;
        private readonly IFenConverter _fenConverter;
        private readonly ISanParser _sanParser;
        private readonly ISanConverter _sanConverter;

        public ChessTaskService(
            IChessTaskRepository chessTaskRepository,
            IChessTaskCategoryRepository categoryRepository,
            IUserRepository userRepository,
            IUserTaskProgressRepository progressRepository,
            IFenConverter fenConverter,
            ISanParser sanParser,
            ISanConverter sanConverter)
        {
            _chessTaskRepository = chessTaskRepository;
            _categoryRepository = categoryRepository;
            _userRepository = userRepository;
            _progressRepository = progressRepository;
            _fenConverter = fenConverter;
            _sanParser = sanParser;
            _sanConverter = sanConverter;
        }

        public async Task CreateChessTaskAsync(
            CreateChessTaskRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            await EnsureCategoryExistsAsync(request.CategoryId, ct);

            var task = CreateTask(
                await _chessTaskRepository.GetNextIdAsync(ct),
                request.Title,
                request.Description,
                request.Fen,
                request.Solution,
                request.CategoryId);

            await _chessTaskRepository.CreateChessTaskAsync(task, ct);

            var users = await _userRepository.GetAllUsersAsync(ct);

            foreach (var user in users)
            {
                var progress = new UserTaskProgress(user.Id, task);

                await _progressRepository.CreateUserTaskProgressAsync(
                    progress,
                    ct);
            }
        }

        public async Task UpdateChessTaskAsync(
            UpdateChessTaskRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            var existingTask =
                await _chessTaskRepository.GetChessTaskByIdAsync(
                    request.Id,
                    ct);

            if (existingTask is null)
                throw new KeyNotFoundException(
                    $"Chess task with ID {request.Id} was not found.");

            await EnsureCategoryExistsAsync(request.CategoryId, ct);

            var updatedTask = CreateTask(
                request.Id,
                request.Title,
                request.Description,
                request.Fen,
                request.Solution,
                request.CategoryId);

            var progresses =
                await _progressRepository.GetAllUserTaskProgressesAsync(ct);

            foreach (var progress in progresses.Where(
                         progress => progress.TaskId == request.Id))
            {
                await _progressRepository.DeleteUserTaskProgressAsync(
                    progress.UserId,
                    request.Id,
                    ct);
            }

            await _chessTaskRepository.UpdateChessTaskAsync(updatedTask, ct);

            var users = await _userRepository.GetAllUsersAsync(ct);

            foreach (var user in users)
            {
                var progress = new UserTaskProgress(user.Id, updatedTask);

                await _progressRepository.CreateUserTaskProgressAsync(
                    progress,
                    ct);
            }
        }

        public async Task DeleteChessTaskAsync(
            DeleteChessTaskRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            var task = await _chessTaskRepository.GetChessTaskByIdAsync(
                request.Id,
                ct);

            if (task is null)
                throw new KeyNotFoundException(
                    $"Chess task with ID {request.Id} was not found.");

            var progresses =
                await _progressRepository.GetAllUserTaskProgressesAsync(ct);

            foreach (var progress in progresses.Where(
                         progress => progress.TaskId == request.Id))
            {
                await _progressRepository.DeleteUserTaskProgressAsync(
                    progress.UserId,
                    request.Id,
                    ct);
            }

            await _chessTaskRepository.DeleteChessTaskAsync(request.Id, ct);
        }

        public async Task<ChessTaskResponse> GetChessTaskAsync(
            GetChessTaskRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            var task = await _chessTaskRepository.GetChessTaskByIdAsync(
                request.Id,
                ct);

            if (task is null)
                throw new KeyNotFoundException(
                    $"Chess task with ID {request.Id} was not found.");

            var category = await _categoryRepository.GetCategoryByIdAsync(
                task.CategoryId,
                ct);

            if (category is null)
                throw new KeyNotFoundException(
                    $"Category with ID {task.CategoryId} was not found.");

            return MapToResponse(task, category.Name);
        }

        public async Task<ChessTasksResponse> GetChessTasksAsync(
            GetChessTasksRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            var tasks = await _chessTaskRepository.GetAllChessTasksAsync(ct);
            var categories = await _categoryRepository.GetAllCategoriesAsync(ct);

            var categoryNames = categories.ToDictionary(
                category => category.Id,
                category => category.Name);

            var filteredTasks = tasks
                .Where(task =>
                    !request.CategoryId.HasValue ||
                    task.CategoryId == request.CategoryId.Value)
                .Where(task => categoryNames.ContainsKey(task.CategoryId))
                .Select(task => MapToResponse(
                    task,
                    categoryNames[task.CategoryId]))
                .ToList();

            return new ChessTasksResponse
            {
                Tasks = filteredTasks
            };
        }

        public async Task<ChessTaskResponse?> GetNextChessTaskAsync(
            GetNextChessTaskRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            var tasks = await _chessTaskRepository.GetAllChessTasksAsync(ct);
            var categories = await _categoryRepository.GetAllCategoriesAsync(ct);
            var progresses =
                await _progressRepository.GetAllUserTaskProgressesAsync(ct);

            var categoryNames = categories.ToDictionary(
                category => category.Id,
                category => category.Name);

            var availableTasks = tasks
                .Where(task =>
                    !request.CategoryId.HasValue ||
                    task.CategoryId == request.CategoryId.Value)
                .Where(task => categoryNames.ContainsKey(task.CategoryId))
                .OrderBy(task => task.Id)
                .ToList();

            foreach (var task in availableTasks)
            {
                var progress = progresses.FirstOrDefault(
                    item => item.UserId == request.UserId &&
                            item.TaskId == task.Id);

                if (progress is not null &&
                    progress.Status == TaskProgressStatus.InProgress)
                {
                    return MapToResponse(
                        task,
                        categoryNames[task.CategoryId],
                        progress.CurrentBoard);
                }
            }

            foreach (var task in availableTasks)
            {
                var progress = progresses.FirstOrDefault(
                    item => item.UserId == request.UserId &&
                            item.TaskId == task.Id);

                if (progress?.Status == TaskProgressStatus.Completed)
                    continue;

                if (progress is null)
                {
                    progress = new UserTaskProgress(request.UserId, task);

                    await _progressRepository.CreateUserTaskProgressAsync(
                        progress,
                        ct);
                }

                return MapToResponse(
                    task,
                    categoryNames[task.CategoryId],
                    progress.CurrentBoard);
            }

            return null;
        }

        public async Task<SolveChessTaskResponse> SolveChessTaskAsync(
            SolveChessTaskRequest request,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(request);

            var task = await _chessTaskRepository.GetChessTaskByIdAsync(
                request.TaskId,
                ct);

            if (task is null)
                throw new KeyNotFoundException(
                    $"Chess task with ID {request.TaskId} was not found.");

            var progress =
                await _progressRepository.GetUserTaskProgressAsync(
                    request.UserId,
                    request.TaskId,
                    ct);

            if (progress is null)
            {
                progress = new UserTaskProgress(request.UserId, task);

                await _progressRepository.CreateUserTaskProgressAsync(
                    progress,
                    ct);
            }

            if (progress.Status == TaskProgressStatus.Completed)
            {
                return CreateSolveResponse(
                    false,
                    true,
                    "Задача уже решена.",
                    progress.CurrentBoard);
            }

            Move playerMove;

            try
            {
                playerMove = _sanParser.Parse(
                    request.Move,
                    progress.CurrentBoard);
            }
            catch (Exception exception) when (
                exception is ArgumentException or
                FormatException or
                InvalidOperationException)
            {
                return CreateSolveResponse(
                    false,
                    false,
                    "Некорректный ход.",
                    progress.CurrentBoard);
            }

            var expectedMove = task.Solution.ElementAt(
                progress.CurrentMoveIndex);

            if (!IsSameMove(playerMove, expectedMove))
            {
                return CreateSolveResponse(
                    false,
                    false,
                    "Неверный ход. Попробуйте ещё раз.",
                    progress.CurrentBoard);
            }

            progress.CurrentBoard.MakeMove(playerMove);
            progress.AdvanceMove();

            if (progress.CurrentMoveIndex < task.Solution.Count)
            {
                var replyMove = FindLegalMove(
                    progress.CurrentBoard,
                    task.Solution.ElementAt(progress.CurrentMoveIndex));

                if (replyMove is null)
                {
                    throw new InvalidOperationException(
                        "The task solution contains an illegal reply move.");
                }

                progress.CurrentBoard.MakeMove(replyMove);
                progress.AdvanceMove();
            }

            var isCompleted =
                progress.CurrentMoveIndex == task.Solution.Count;

            if (isCompleted)
                progress.Complete();

            await _progressRepository.UpdateUserTaskProgressAsync(
                progress,
                ct);

            return CreateSolveResponse(
                true,
                isCompleted,
                isCompleted
                    ? "Задача решена!"
                    : "Верно!",
                progress.CurrentBoard);
        }

        private ChessTask CreateTask(
            int id,
            string title,
            string description,
            string fen,
            IEnumerable<string> sanSolution,
            int categoryId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fen);
            ArgumentNullException.ThrowIfNull(sanSolution);

            var startPosition = CreateBoardFromFen(fen);
            var solutionBoard = CloneBoard(startPosition);
            var solution = new List<ExerciseSolutionMove>();

            foreach (var san in sanSolution)
            {
                var move = _sanParser.Parse(san, solutionBoard);

                solution.Add(new ExerciseSolutionMove
                {
                    From = move.From,
                    To = move.To,
                    Type = move.Type,
                    Promotion = move.Promotion
                });

                solutionBoard.MakeMove(move);
            }

            return new ChessTask(
                id,
                title,
                description,
                startPosition,
                solution,
                categoryId);
        }

        private ChessBoard CreateBoardFromFen(string fen)
        {
            var position = _fenConverter.FromFen(fen);

            var castlingRights = CastlingRights.None;

            if (position.CastlingAvailability.Contains('K'))
                castlingRights |= CastlingRights.WhiteKingSide;

            if (position.CastlingAvailability.Contains('Q'))
                castlingRights |= CastlingRights.WhiteQueenSide;

            if (position.CastlingAvailability.Contains('k'))
                castlingRights |= CastlingRights.BlackKingSide;

            if (position.CastlingAvailability.Contains('q'))
                castlingRights |= CastlingRights.BlackQueenSide;

            var chessPosition = new ChessPosition(
                position.SideToMove,
                castlingRights,
                position.EnPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber);

            return new ChessBoard(position.Setup, chessPosition);
        }

        private string ConvertBoardToFen(ChessBoard board)
        {
            var position = board.Position;
            var castlingAvailability = new System.Text.StringBuilder();

            if (position.CastlingRights.HasFlag(
                    CastlingRights.WhiteKingSide))
                castlingAvailability.Append('K');

            if (position.CastlingRights.HasFlag(
                    CastlingRights.WhiteQueenSide))
                castlingAvailability.Append('Q');

            if (position.CastlingRights.HasFlag(
                    CastlingRights.BlackKingSide))
                castlingAvailability.Append('k');

            if (position.CastlingRights.HasFlag(
                    CastlingRights.BlackQueenSide))
                castlingAvailability.Append('q');

            var fenPosition = new FenPosition(
                board.CreateSetup(),
                position.SideToMove,
                castlingAvailability.Length == 0
                    ? "-"
                    : castlingAvailability.ToString(),
                position.EnPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber);

            return _fenConverter.ToFen(fenPosition);
        }

        private static ChessBoard CloneBoard(ChessBoard board)
        {
            return new ChessBoard(
                board.CreateSetup(),
                board.Position);
        }

        private static bool IsSameMove(
            Move move,
            ExerciseSolutionMove solutionMove)
        {
            return move.From == solutionMove.From &&
                   move.To == solutionMove.To &&
                   move.Type == solutionMove.Type &&
                   move.Promotion == solutionMove.Promotion;
        }

        private static Move? FindLegalMove(
            ChessBoard board,
            ExerciseSolutionMove solutionMove)
        {
            return board.GetLegalMoves().FirstOrDefault(
                move => IsSameMove(move, solutionMove));
        }

        private ChessTaskResponse MapToResponse(
            ChessTask task,
            string categoryName,
            ChessBoard? board = null)
        {
            return new ChessTaskResponse
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Fen = ConvertBoardToFen(board ?? task.StartPosition),
                CategoryId = task.CategoryId,
                CategoryName = categoryName
            };
        }

        private SolveChessTaskResponse CreateSolveResponse(
            bool isCorrect,
            bool isCompleted,
            string message,
            ChessBoard board)
        {
            return new SolveChessTaskResponse
            {
                IsCorrect = isCorrect,
                IsCompleted = isCompleted,
                Message = message,
                Fen = ConvertBoardToFen(board)
            };
        }

        private async Task EnsureCategoryExistsAsync(
            int categoryId,
            CancellationToken ct)
        {
            var category = await _categoryRepository.GetCategoryByIdAsync(
                categoryId,
                ct);

            if (category is null)
                throw new KeyNotFoundException(
                    $"Category with ID {categoryId} was not found.");
        }
    }
}
