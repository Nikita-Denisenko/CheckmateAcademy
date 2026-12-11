using System.Text;
using CheckmateAcademy.Application.DTOs.Requests.Exercises;
using CheckmateAcademy.Application.DTOs.Responses.Exercises;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Courses;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.Services;

public class ExerciseService : IExerciseService
{
    private readonly IExerciseRepository _exerciseRepository;
    private readonly IUserExerciseProgressRepository _progressRepository;
    private readonly IUserCourseRepository _userCourseRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IFenConverter _fenConverter;
    private readonly ISanParser _sanParser;

    public ExerciseService(
        IExerciseRepository exerciseRepository,
        IUserExerciseProgressRepository progressRepository,
        IUserCourseRepository userCourseRepository,
        ICourseRepository courseRepository,
        ICurrentUserService currentUserService,
        IFenConverter fenConverter,
        ISanParser sanParser)
    {
        _exerciseRepository = exerciseRepository;
        _progressRepository = progressRepository;
        _userCourseRepository = userCourseRepository;
        _courseRepository = courseRepository;
        _currentUserService = currentUserService;
        _fenConverter = fenConverter;
        _sanParser = sanParser;
    }

    public async Task<SolveExerciseResponse> SolveExerciseAsync(
        SolveExerciseRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Move);

        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedAccessException("User is not authenticated.");

        var exercise = await _exerciseRepository.GetExerciseByIdAsync(
            request.ExerciseId,
            ct);

        if (exercise is null)
            throw new KeyNotFoundException(
                $"Exercise with ID {request.ExerciseId} was not found.");

        var progress = await _progressRepository.GetUserExerciseProgressAsync(
            userId,
            exercise.Id,
            ct);

        if (progress is null)
        {
            progress = new UserExerciseProgress(userId, exercise);

            await _progressRepository.CreateUserExerciseProgressAsync(
                progress,
                ct);
        }

        if (progress.Status == ExerciseProgressStatus.Completed)
        {
            return CreateSolveResponse(
                false,
                true,
                "Упражнение уже решено.",
                progress.CurrentBoard);
        }

        if (progress.CurrentMoveIndex >= exercise.Solution.Count)
        {
            throw new InvalidOperationException(
                "The exercise progress contains an invalid move index.");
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

        var expectedMove = exercise.Solution.ElementAt(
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

        if (progress.CurrentMoveIndex < exercise.Solution.Count)
        {
            var replyMove = FindLegalMove(
                progress.CurrentBoard,
                exercise.Solution.ElementAt(progress.CurrentMoveIndex));

            if (replyMove is null)
            {
                throw new InvalidOperationException(
                    "The exercise solution contains an illegal reply move.");
            }

            progress.CurrentBoard.MakeMove(replyMove);
            progress.AdvanceMove();
        }

        var isCompleted =
            progress.CurrentMoveIndex == exercise.Solution.Count;

        if (isCompleted)
        {
            progress.Complete();

            await UpdateCourseProgressAsync(
                userId,
                exercise,
                ct);
        }

        await _progressRepository.UpdateUserExerciseProgressAsync(
            progress,
            ct);

        return CreateSolveResponse(
            true,
            isCompleted,
            isCompleted ? "Упражнение решено!" : "Верно!",
            progress.CurrentBoard,
            isCompleted ? exercise.Points : 0);
    }

    private async Task UpdateCourseProgressAsync(
        int userId,
        Exercise exercise,
        CancellationToken ct)
    {
        var userCourses = await _userCourseRepository.GetAllUserCoursesAsync(ct);
        var courses = await _courseRepository.GetAllCoursesAsync(ct);

        var enrolledCourses = userCourses
            .Where(userCourse => userCourse.UserId == userId)
            .ToList();

        var updated = false;

        foreach (var userCourse in enrolledCourses)
        {
            var course = courses.FirstOrDefault(
                item => item.Id == userCourse.CourseId);

            if (course is null)
                continue;

            var lesson = course.Lessons.FirstOrDefault(
                item => item.Slides
                    .OfType<ExerciseSlide>()
                    .Any(slide => slide.ExerciseId == exercise.Id));

            if (lesson is null)
                continue;

            var lessonProgress = userCourse.Progress.LessonsProgress
                .FirstOrDefault(item => item.LessonId == lesson.Id);

            if (lessonProgress is null)
            {
                throw new InvalidOperationException(
                    $"Progress for lesson {lesson.Id} was not found.");
            }

            if (lessonProgress.IsCompleted)
                continue;

            var updatedLessonProgress = new LessonProgress(
                lessonProgress.LessonId,
                lessonProgress.ReceivedPoints + exercise.Points,
                lessonProgress.TotalPoints,
                lessonProgress.TotalSlides,
                lessonProgress.CompletedSlides + 1);

            var lessonsProgress = userCourse.Progress.LessonsProgress
                .Select(item => item.LessonId == lesson.Id
                    ? updatedLessonProgress
                    : item)
                .ToList();

            userCourse.UpdateProgress(new CourseProgress(lessonsProgress));

            await _userCourseRepository.UpdateUserCourseAsync(
                userCourse,
                ct);

            updated = true;
        }

        if (!updated)
        {
            throw new InvalidOperationException(
                $"Exercise {exercise.Id} was not found in any enrolled course.");
        }
    }

    private bool IsSameMove(
        Move move,
        ExerciseSolutionMove solutionMove)
    {
        return move.From == solutionMove.From &&
               move.To == solutionMove.To &&
               move.Type == solutionMove.Type &&
               move.Promotion == solutionMove.Promotion;
    }

    private Move? FindLegalMove(
        ChessBoard board,
        ExerciseSolutionMove solutionMove)
    {
        return board.GetLegalMoves().FirstOrDefault(
            move => IsSameMove(move, solutionMove));
    }

    private string ConvertBoardToFen(ChessBoard board)
    {
        var position = board.Position;
        var castlingAvailability = new StringBuilder();

        if (position.CastlingRights.HasFlag(CastlingRights.WhiteKingSide))
            castlingAvailability.Append('K');

        if (position.CastlingRights.HasFlag(CastlingRights.WhiteQueenSide))
            castlingAvailability.Append('Q');

        if (position.CastlingRights.HasFlag(CastlingRights.BlackKingSide))
            castlingAvailability.Append('k');

        if (position.CastlingRights.HasFlag(CastlingRights.BlackQueenSide))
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

    private SolveExerciseResponse CreateSolveResponse(
        bool isCorrect,
        bool isCompleted,
        string message,
        ChessBoard board,
        int receivedPoints = 0)
    {
        return new SolveExerciseResponse
        {
            IsCorrect = isCorrect,
            IsCompleted = isCompleted,
            Message = message,
            Fen = ConvertBoardToFen(board),
            ReceivedPoints = receivedPoints
        };
    }
}