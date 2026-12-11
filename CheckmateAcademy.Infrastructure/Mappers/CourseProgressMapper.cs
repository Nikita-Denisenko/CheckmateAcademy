using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.ValueObjects.Courses;

namespace CheckmateAcademy.Infrastructure.Mappers;

public static class CourseProgressMapper
{
    public static List<LessonProgressData> ToData(CourseProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        return progress.LessonsProgress
            .Select(lesson => new LessonProgressData(
                lesson.LessonId,
                lesson.ReceivedPoints,
                lesson.TotalPoints,
                lesson.CompletedSlides,
                lesson.TotalSlides))
            .ToList();
    }

    public static CourseProgress ToDomain(
        IEnumerable<LessonProgressData> lessonsProgress)
    {
        ArgumentNullException.ThrowIfNull(lessonsProgress);

        var lessons = lessonsProgress
            .Select(lesson => new LessonProgress(
                lesson.LessonId,
                lesson.ReceivedPoints,
                lesson.TotalPoints,
                lesson.TotalSlides,
                lesson.CompletedSlides))
            .ToList();

        return new CourseProgress(lessons);
    }
}

