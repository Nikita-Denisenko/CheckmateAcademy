using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;

namespace CheckmateAcademy.Infrastructure.Mappers;

public static class CourseMapper
{
    public static CourseData ToData(Course course)
    {
        ArgumentNullException.ThrowIfNull(course);

        return new CourseData(
            course.Id,
            course.Name,
            course.Description,
            course.ImagePath);
    }

    public static Course ToDomain(
        CourseData data,
        IEnumerable<Lesson> lessons)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(lessons);

        return new Course(
            data.Id,
            data.Name,
            data.Description,
            data.ImagePath,
            lessons);
    }
}
