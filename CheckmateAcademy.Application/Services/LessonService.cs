using CheckmateAcademy.Application.DTOs.Requests.Courses;
using CheckmateAcademy.Application.DTOs.Requests.Lessons;
using CheckmateAcademy.Application.DTOs.Responses.Courses;
using CheckmateAcademy.Application.DTOs.Responses.Lessons;
using CheckmateAcademy.Application.DTOs.Responses.Lessons.Slides.ContentSlide;
using CheckmateAcademy.Application.DTOs.Responses.Lessons.Slides.ExerciseSlide;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Content;
using CheckmateAcademy.Domain.ValueObjects.Courses;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Application.Services;

public class LessonService : ILessonService
{
    private readonly ICourseRepository _courseRepository;
    private readonly IUserCourseRepository _userCourseRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IFenConverter _fenConverter;

    public LessonService(
        ICourseRepository courseRepository,
        IUserCourseRepository userCourseRepository,
        ICurrentUserService currentUserService,
        IFenConverter fenConverter)
    {
        _courseRepository = courseRepository;
        _userCourseRepository = userCourseRepository;
        _currentUserService = currentUserService;
        _fenConverter = fenConverter;
    }

    public async Task<OpenLessonResponse> OpenLessonAsync(
        OpenLessonRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (course, lesson, userCourse) = await GetLessonContextAsync(
            request.CourseId,
            request.LessonId,
            ct);

        userCourse.RegisterActivity();

        await _userCourseRepository.UpdateUserCourseAsync(userCourse, ct);

        return CreateOpenLessonResponse(lesson, userCourse.Progress);
    }

    public async Task<OpenLessonResponse> NextSlideAsync(
    NextSlideRequest request,
    CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (_, lesson, userCourse) = await GetLessonContextAsync(
            request.CourseId,
            request.LessonId,
            ct);

        var slides = lesson.Slides
            .OrderBy(slide => slide.Order)
            .ToList();

        if (slides.Count == 0)
        {
            throw new InvalidOperationException(
                "Lesson does not contain any slides.");
        }

        var lessonProgress = userCourse.Progress.LessonsProgress
            .FirstOrDefault(progress => progress.LessonId == lesson.Id);

        if (lessonProgress is null)
        {
            throw new InvalidOperationException(
                "Lesson progress was not found.");
        }

        var currentSlideOrder = Math.Min(
            lessonProgress.CompletedSlides + 1,
            slides.Count);

        var currentSlide = slides.First(
            slide => slide.Order == currentSlideOrder);

        if (currentSlide is ContentSlide &&
            lessonProgress.CompletedSlides < lessonProgress.TotalSlides)
        {
            var updatedProgress = userCourse.Progress.LessonsProgress
                .Select(progress =>
                    progress.LessonId == lesson.Id
                        ? new LessonProgress(
                            progress.LessonId,
                            progress.ReceivedPoints,
                            progress.TotalPoints,
                            progress.TotalSlides,
                            progress.CompletedSlides + 1)
                        : progress)
                .ToList();

            userCourse.UpdateProgress(new CourseProgress(updatedProgress));
        }
        else
        {
            userCourse.RegisterActivity();
        }

        await _userCourseRepository.UpdateUserCourseAsync(userCourse, ct);

        return CreateOpenLessonResponse(lesson, userCourse.Progress);
    }

    private async Task<(Course Course, Lesson Lesson, UserCourse UserCourse)>
        GetLessonContextAsync(
            int courseId,
            int lessonId,
            CancellationToken ct)
    {
        if (courseId <= 0)
        {
            throw new ArgumentException(
                "CourseId must be greater than zero.",
                nameof(courseId));
        }

        if (lessonId <= 0)
        {
            throw new ArgumentException(
                "LessonId must be greater than zero.",
                nameof(lessonId));
        }

        var userId = _currentUserService.UserId;

        if (userId is null)
        {
            throw new UnauthorizedAccessException(
                "User is not authenticated.");
        }

        var course = await _courseRepository.GetCourseByIdAsync(courseId, ct);

        if (course is null)
        {
            throw new KeyNotFoundException(
                $"Course with id {courseId} was not found.");
        }

        var lesson = course.Lessons.FirstOrDefault(
            item => item.Id == lessonId);

        if (lesson is null)
        {
            throw new KeyNotFoundException(
                $"Lesson with id {lessonId} was not found in this course.");
        }

        var userCourse = await _userCourseRepository.GetUserCourseAsync(
            userId.Value,
            courseId,
            ct);

        if (userCourse is null)
        {
            throw new InvalidOperationException(
                "User is not enrolled in this course.");
        }

        return (course, lesson, userCourse);
    }

    private OpenLessonResponse CreateOpenLessonResponse(
        Lesson lesson,
        CourseProgress progress)
    {
        var lessonProgress = progress.LessonsProgress
            .FirstOrDefault(item => item.LessonId == lesson.Id);

        if (lessonProgress is null)
        {
            throw new InvalidOperationException(
                "Lesson progress was not found.");
        }

        var slides = lesson.Slides
            .OrderBy(slide => slide.Order)
            .ToList();

        if (slides.Count == 0)
        {
            throw new InvalidOperationException(
                "Lesson does not contain any slides.");
        }

        var currentSlideOrder = Math.Min(
            lessonProgress.CompletedSlides + 1,
            slides.Count);

        var currentSlide = slides.First(
            slide => slide.Order == currentSlideOrder);

        return new OpenLessonResponse
        {
            Lesson = new LessonLearningResponse
            {
                Id = lesson.Id,
                Title = lesson.Title,
                Order = lesson.Order,
                CurrentSlideOrder = currentSlideOrder,
                SlidesCount = slides.Count,
                CurrentSlide = MapSlide(currentSlide),
                HasPreviousSlide = currentSlideOrder > 1,
                HasNextSlide = currentSlideOrder < slides.Count
            }
        };
    }

    private LessonSlideResponse MapSlide(LessonSlide slide)
    {
        return slide switch
        {
            ContentSlide contentSlide => new LessonSlideResponse
            {
                Title = contentSlide.Title,
                Order = contentSlide.Order,
                CreatedAt = contentSlide.CreatedAt,
                Type = "Content",
                Content = new ContentSlideResponse(
                contentSlide.Title,
                contentSlide.Order,
                contentSlide.CreatedAt,
                contentSlide.Content.Blocks
        .Select(MapContentBlock)
        .ToList())
            },

            ExerciseSlide exerciseSlide => new LessonSlideResponse
            {
                Title = exerciseSlide.Title,
                Order = exerciseSlide.Order,
                CreatedAt = exerciseSlide.CreatedAt,
                Type = "Exercise",
                Exercise = new ExerciseSlideResponse
                {
                    ExerciseId = exerciseSlide.ExerciseId,
                    Title = exerciseSlide.Exercise.Title,
                    Description = exerciseSlide.Exercise.Description,
                    Fen = CreateFen(exerciseSlide.Exercise.StartPosition),
                    Points = exerciseSlide.Exercise.Points
                }
            },

            _ => throw new InvalidOperationException(
                $"Unsupported slide type: {slide.GetType().Name}.")
        };
    }

    private static ContentBlockResponse MapContentBlock(ContentBlock block)
    {
        return block switch
        {
            ImageBlock imageBlock => new ContentBlockResponse(
                imageBlock.Order,
                null,
                imageBlock.ImageUrl),

            TextBlock textBlock => new ContentBlockResponse(
                textBlock.Order,
                textBlock.Text,
                null),

            _ => throw new InvalidOperationException(
                $"Unsupported content block type: {block.GetType().Name}.")
        };
    }

    private string CreateFen(ChessBoardSetup setup)
    {
        var board = new ChessBoard(setup);

        var fenPosition = new FenPosition(
            board.CreateSetup(),
            board.Position.SideToMove,
            ToCastlingAvailability(board.Position.CastlingRights),
            board.Position.EnPassantTarget,
            board.Position.HalfmoveClock,
            board.Position.FullmoveNumber);

        return _fenConverter.ToFen(fenPosition);
    }

    private static string ToCastlingAvailability(CastlingRights rights)
    {
        var result = string.Empty;

        if (rights.HasFlag(CastlingRights.WhiteKingSide))
            result += "K";

        if (rights.HasFlag(CastlingRights.WhiteQueenSide))
            result += "Q";

        if (rights.HasFlag(CastlingRights.BlackKingSide))
            result += "k";

        if (rights.HasFlag(CastlingRights.BlackQueenSide))
            result += "q";

        return result.Length == 0 ? "-" : result;
    }
}