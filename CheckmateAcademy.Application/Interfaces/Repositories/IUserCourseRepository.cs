using CheckmateAcademy.Domain.Entities;

namespace CheckmateAcademy.Application.Interfaces.Repositories;

public interface IUserCourseRepository
{
    Task CreateUserCourseAsync(UserCourse userCourse, CancellationToken ct);

    Task<UserCourse?> GetUserCourseAsync(
        int userId,
        int courseId,
        CancellationToken ct);

    Task<List<UserCourse>> GetAllUserCoursesAsync(CancellationToken ct);

    Task UpdateUserCourseAsync(UserCourse userCourse, CancellationToken ct);

    Task DeleteUserCourseAsync(
        int userId,
        int courseId,
        CancellationToken ct);
}

