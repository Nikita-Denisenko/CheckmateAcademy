using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;

namespace CheckmateAcademy.Infrastructure.Mappers;

public static class UserCourseMapper
{
    public static CourseProgressData ToData(UserCourse userCourse)
    {
        ArgumentNullException.ThrowIfNull(userCourse);

        return new CourseProgressData(
            userCourse.UserId,
            userCourse.CourseId,
            CourseProgressMapper.ToData(userCourse.Progress),
            userCourse.LastAccessedAt);
    }

    public static UserCourse ToDomain(CourseProgressData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        return new UserCourse(
            data.UserId,
            data.CourseId,
            CourseProgressMapper.ToDomain(data.LessonProgress),
            data.LastAccessedAt);
    }
}

