
using CheckmateAcademy.Application.DTOs.Requests.Courses;
using CheckmateAcademy.Application.DTOs.Responses.Courses;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.ValueObjects.Courses;

namespace CheckmateAcademy.Application.Services;

public class CourseService : ICourseService
{
    private readonly ICourseRepository _courseRepository;
    private readonly IUserCourseRepository _userCourseRepository;
    private readonly ICurrentUserService _currentUserService;

    public CourseService(
        ICourseRepository courseRepository,
        IUserCourseRepository userCourseRepository,
        ICurrentUserService currentUserService)
    {
        _courseRepository = courseRepository
            ?? throw new ArgumentNullException(nameof(courseRepository));

        _userCourseRepository = userCourseRepository
            ?? throw new ArgumentNullException(nameof(userCourseRepository));

        _currentUserService = currentUserService
            ?? throw new ArgumentNullException(nameof(currentUserService));
    }

    public async Task<GetCoursesResponse> GetCoursesAsync(
        GetCoursesRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var courses = await _courseRepository.GetAllCoursesAsync(ct);
        var userId = GetCurrentUserId();

        var userCourses = await _userCourseRepository.GetAllUserCoursesAsync(ct);

        var currentUserCourses = userCourses
            .Where(uc => uc.UserId == userId)
            .ToDictionary(uc => uc.CourseId);

        var result = courses
            .Where(course =>
                request.Filter == CourseFilter.All ||
                currentUserCourses.ContainsKey(course.Id))
            .Select(course =>
            {
                currentUserCourses.TryGetValue(
                    course.Id,
                    out var userCourse);

                return new CourseListItemResponse
                {
                    Id = course.Id,
                    Name = course.Name,
                    Description = course.Description,
                    LessonsCount = course.Lessons.Count,
                    IsEnrolled = userCourse is not null,
                    CompletedLessonsCount = userCourse?.Progress.LessonsProgress
                        .Count(lesson => lesson.IsCompleted) ?? 0,
                    ImagePath = course.ImagePath
                };
            })
            .ToList();

        return new GetCoursesResponse
        {
            Courses = result
        };
    }

    public async Task<GetCourseDetailsResponse> GetCourseDetailsAsync(
        GetCourseDetailsRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var course = await _courseRepository.GetCourseByIdAsync(
            request.CourseId,
            ct)
            ?? throw new InvalidOperationException("Course not found.");

        var userCourse = await _userCourseRepository.GetUserCourseAsync(
            GetCurrentUserId(),
            course.Id,
            ct);

        return new GetCourseDetailsResponse
        {
            Id = course.Id,
            Name = course.Name,
            Description = course.Description,
            LessonsCount = course.Lessons.Count,
            IsEnrolled = userCourse is not null,
            CompletedLessonsCount = userCourse?.Progress.LessonsProgress
                .Count(lesson => lesson.IsCompleted) ?? 0,
            ProgressPercentage = userCourse?.Progress.CompletionPercentage ?? 0,
            ImagePath = course.ImagePath
        };
    }

    public async Task<EnrollCourseResponse> EnrollCourseAsync(
        EnrollCourseRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var userId = GetCurrentUserId();

        var course = await _courseRepository.GetCourseByIdAsync(
            request.CourseId,
            ct)
            ?? throw new InvalidOperationException("Course not found.");

        var existingUserCourse = await _userCourseRepository.GetUserCourseAsync(
            userId,
            course.Id,
            ct);

        if (existingUserCourse is not null)
        {
            return new EnrollCourseResponse
            {
                CourseId = course.Id,
                IsEnrolled = true
            };
        }

        if (course.Lessons.Count == 0)
        {
            throw new InvalidOperationException(
                "Cannot enroll in a course without lessons.");
        }

        var lessonsProgress = course.Lessons
            .Select(lesson => new LessonProgress(
                lesson.Id,
                0,
                lesson.Slides
                    .OfType<ExerciseSlide>()
                    .Sum(slide => slide.Exercise.Points),
                lesson.Slides.Count))
            .ToList();

        var progress = new CourseProgress(lessonsProgress);

        var userCourse = new UserCourse(
            userId,
            course.Id,
            progress,
            DateTime.UtcNow);

        await _userCourseRepository.CreateUserCourseAsync(
            userCourse,
            ct);

        return new EnrollCourseResponse
        {
            CourseId = course.Id,
            IsEnrolled = true
        };
    }

    public async Task LeaveCourseAsync(
        LeaveCourseRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var userId = GetCurrentUserId();

        var userCourse = await _userCourseRepository.GetUserCourseAsync(
            userId,
            request.CourseId,
            ct);

        if (userCourse is null)
            return;

        await _userCourseRepository.DeleteUserCourseAsync(
            userId,
            request.CourseId,
            ct);
    }

    private int GetCurrentUserId()
    {
        return _currentUserService.UserId
            ?? throw new UnauthorizedAccessException(
                "User is not authenticated.");
    }
}
