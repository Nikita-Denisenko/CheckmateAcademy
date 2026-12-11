using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Application.Interfaces.ChessEngine;

namespace CheckmateAcademy.Infrastructure.Mappers;

public static class LessonMapper
{
    public static LessonData ToData(
        Lesson lesson,
        int courseId,
        IFenConverter fenConverter,
        ISanConverter sanConverter)
    {
        ArgumentNullException.ThrowIfNull(lesson);

        return new LessonData(
            lesson.Id,
            courseId,
            lesson.Title,
            lesson.Description,
            lesson.Order,
            lesson.Slides
                .Select(slide => LessonSlideMapper.ToData(
                    slide,
                    fenConverter,
                    sanConverter))
                .ToList());
    }

    public static Lesson ToDomain(
        LessonData data,
        IFenConverter fenConverter,
        ISanParser sanParser)
    {
        ArgumentNullException.ThrowIfNull(data);

        return new Lesson(
            data.Id,
            data.Title,
            data.Description,
            data.Order,
            data.Slides.Select(slide =>
                LessonSlideMapper.ToDomain(
                    slide,
                    fenConverter,
                    sanParser)));
    }
}