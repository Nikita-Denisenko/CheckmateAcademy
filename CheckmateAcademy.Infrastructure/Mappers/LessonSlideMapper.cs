using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Application.Interfaces.ChessEngine;
using CheckmateAcademy.Domain.Entities;
using CheckmateAcademy.Domain.ValueObjects.Content;

namespace CheckmateAcademy.Infrastructure.Mappers;

public static class LessonSlideMapper
{
    public static LessonSlideData ToData(
        LessonSlide slide,
        IFenConverter fenConverter,
        ISanConverter sanConverter)
    {
        ArgumentNullException.ThrowIfNull(slide);

        return slide switch
        {
            ContentSlide contentSlide => new LessonSlideData
            {
                Title = contentSlide.Title,
                Order = contentSlide.Order,
                CreatedAt = contentSlide.CreatedAt,
                SlideContentData = new SlideContentData(
                    contentSlide.Content.Blocks
                        .Select(ToData)
                        .ToList())
            },

            ExerciseSlide exerciseSlide => new LessonSlideData
            {
                Title = exerciseSlide.Title,
                Order = exerciseSlide.Order,
                CreatedAt = exerciseSlide.CreatedAt,
                ExerciseData = ExerciseMapper.ToData(
                    exerciseSlide.Exercise,
                    fenConverter,
                    sanConverter)
            },

            _ => throw new NotSupportedException(
                $"Unsupported lesson slide type: {slide.GetType().Name}.")
        };
    }

    public static LessonSlide ToDomain(
        LessonSlideData data,
        IFenConverter fenConverter,
        ISanParser sanParser)
    {
        ArgumentNullException.ThrowIfNull(data);

        if ((data.SlideContentData is null) ==
            (data.ExerciseData is null))
        {
            throw new InvalidOperationException(
                "A lesson slide must contain exactly one content type.");
        }

        if (data.SlideContentData is not null)
        {
            var blocks = data.SlideContentData.ContentBlocks
                .Select(ToDomain)
                .ToList();

            return new ContentSlide(
                data.Title,
                data.Order,
                data.CreatedAt,
                new SlideContent(blocks));
        }

        var exercise = ExerciseMapper.ToDomain(
            data.ExerciseData!,
            fenConverter,
            sanParser);

        return new ExerciseSlide(
            data.Title,
            data.Order,
            data.CreatedAt,
            exercise);
    }

    private static ContentBlockData ToData(ContentBlock block)
    {
        return block switch
        {
            ImageBlock imageBlock => new ContentBlockData(
                imageBlock.Order,
                imageBlock.ImageUrl,
                null),

            TextBlock textBlock => new ContentBlockData(
                textBlock.Order,
                null,
                textBlock.Text),

            _ => throw new NotSupportedException(
                $"Unsupported content block type: {block.GetType().Name}.")
        };
    }

    private static ContentBlock ToDomain(ContentBlockData data)
    {
        if (data.ImageUrl is not null && data.Text is null)
            return new ImageBlock(data.ImageUrl, data.Order);

        if (data.Text is not null && data.ImageUrl is null)
            return new TextBlock(data.Text, data.Order);

        throw new InvalidOperationException(
            "A content block must contain either an image or text.");
    }
}