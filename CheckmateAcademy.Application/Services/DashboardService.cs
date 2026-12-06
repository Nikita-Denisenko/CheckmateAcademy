
using CheckmateAcademy.Application.DTOs.Requests.Dashboard;
using CheckmateAcademy.Application.DTOs.Responses.Dashboard;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.Enums;

namespace CheckmateAcademy.Application.Services
{
    public class DashboardService : IDashboardService
    {
        private const int MaxCoursesCount = 3;

        private readonly IUserRepository _userRepository;
        private readonly ICourseRepository _courseRepository;
        private readonly IUserCourseRepository _userCourseRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly IGameRepository _gameRepository;
        private readonly IUserTaskProgressRepository _userTaskProgressRepository;
        private readonly IStudyRepository _studyRepository;

        public DashboardService(
            IUserRepository userRepository,
            ICourseRepository courseRepository,
            IUserCourseRepository userCourseRepository,
            INotificationRepository notificationRepository,
            IGameRepository gameRepository,
            IUserTaskProgressRepository userTaskProgressRepository,
            IStudyRepository studyRepository)
        {
            _userRepository = userRepository;
            _courseRepository = courseRepository;
            _userCourseRepository = userCourseRepository;
            _notificationRepository = notificationRepository;
            _gameRepository = gameRepository;
            _userTaskProgressRepository = userTaskProgressRepository;
            _studyRepository = studyRepository;
        }

        public async Task<DashboardResponse> GetDashboardAsync(
            GetDashboardRequest request,
            CancellationToken ct)
        {
            var userId = request.UserId;

            if (userId <= 0)
                throw new ArgumentException("User ID must be greater than zero.", nameof(userId));

            var user = await _userRepository.GetUserByIdAsync(userId, ct)
                ?? throw new KeyNotFoundException($"User with ID {userId} was not found.");

            var allCourses = await _courseRepository.GetAllCoursesAsync(ct);
            var allUserCourses = await _userCourseRepository.GetAllUserCoursesAsync(ct);
            var allNotifications = await _notificationRepository.GetAllNotificationsAsync(ct);
            var allGames = await _gameRepository.GetAllGamesAsync(ct);
            var allTaskProgresses = await _userTaskProgressRepository.GetAllUserTaskProgressesAsync(ct);
            var allStudies = await _studyRepository.GetAllStudiesAsync(ct);

            var userCourses = allUserCourses
                .Where(userCourse => userCourse.UserId == userId)
                .ToList();

            var enrolledCourseIds = userCourses
                .Select(userCourse => userCourse.CourseId)
                .ToHashSet();

            var activeCourses = userCourses
                .Where(userCourse => !userCourse.Progress.IsCompleted)
                .OrderByDescending(userCourse => userCourse.LastAccessedAt)
                .Take(MaxCoursesCount)
                .ToList();

            var recommendedCourses = allCourses
                .Where(course => !enrolledCourseIds.Contains(course.Id))
                .OrderBy(course => course.Id)
                .Take(MaxCoursesCount)
                .ToList();

            var unreadNotificationsCount = allNotifications.Count(notification =>
                notification.UserId == userId && !notification.IsRead);

            var solvedTasksCount = allTaskProgresses.Count(progress =>
                progress.UserId == userId &&
                progress.Status == TaskProgressStatus.Completed);

            var gamesCount = allGames.Count(game => game.UserId == userId);

            var activeCoursesCount = userCourses.Count(userCourse =>
                !userCourse.Progress.IsCompleted);

            var completedCoursesCount = userCourses.Count(userCourse =>
                userCourse.Progress.IsCompleted);

            var totalPoints = userCourses.Sum(userCourse =>
                userCourse.Progress.ReceivedPoints);

            var statistics = new DashboardStatisticsResponse(
                TotalPoints: totalPoints,
                SolvedTasksCount: solvedTasksCount,
                GamesCount: gamesCount,
                ActiveCoursesCount: activeCoursesCount,
                CompletedCoursesCount: completedCoursesCount,
                StudiesCount: allStudies.Count);

            var myCourses = activeCourses
                .Select(userCourse =>
                {
                    var course = allCourses.FirstOrDefault(course =>
                        course.Id == userCourse.CourseId);

                    return course is null
                        ? null
                        : MapCourse(course, userCourse.Progress);
                })
                .OfType<DashboardCourseResponse>()
                .ToList();

            var recommendedCourseResponses = recommendedCourses
                .Select(course => new DashboardCourseResponse(
                    Id: course.Id,
                    Title: course.Name,
                    Description: course.Description,
                    ProgressPercentage: 0,
                    LessonsCount: course.Lessons.Count,
                    CompletedLessonsCount: 0))
                .ToList();

            return new DashboardResponse(
                UserName: user.Profile.Name,
                AvatarUrl: user.Profile.AvatarUrl,
                UnreadNotificationsCount: unreadNotificationsCount,
                Statistics: statistics,
                MyCourses: myCourses,
                RecommendedCourses: recommendedCourseResponses);
        }

        private static DashboardCourseResponse MapCourse(
            Course course,
            Domain.ValueObjects.Courses.CourseProgress progress)
        {
            return new DashboardCourseResponse(
                Id: course.Id,
                Title: course.Name,
                Description: course.Description,
                ProgressPercentage: progress.CompletionPercentage,
                LessonsCount: course.Lessons.Count,
                CompletedLessonsCount: progress.LessonsProgress.Count(lesson =>
                    lesson.IsCompleted));
        }
    }
}
