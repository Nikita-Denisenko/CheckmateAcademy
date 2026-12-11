
using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Domain.Entities;

namespace CheckmateAcademy.Infrastructure.Mappers;

public static class ExerciseSlideMapper
{
    public static LessonSlideData ToData(
        ExerciseSlide slide,
        IFenConverter fenConverter,
        ISanConverter sanConverter)
    {
        ArgumentNullException.ThrowIfNull(slide);

        return new LessonSlideData
        {
            Title = slide.Title,
            Order = slide.Order,
            CreatedAt = slide.CreatedAt,
            SlideContentData = null,
            ExerciseData = ExerciseMapper.ToData(
                slide.Exercise,
                fenConverter,
                sanConverter)
        };
    }

    public static ExerciseSlide ToDomain(
        LessonSlideData data,
        IFenConverter fenConverter,
        ISanParser sanParser)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.ExerciseData is null)
            throw new ArgumentException(
                "ExerciseData cannot be null.",
                nameof(data));

        if (data.SlideContentData is not null)
            throw new ArgumentException(
                "Exercise slide cannot contain content slide data.",
                nameof(data));

        return new ExerciseSlide(
            data.Title,
            data.Order,
            data.CreatedAt,
            ExerciseMapper.ToDomain(
                data.ExerciseData,
                fenConverter,
                sanParser));
    }
}
