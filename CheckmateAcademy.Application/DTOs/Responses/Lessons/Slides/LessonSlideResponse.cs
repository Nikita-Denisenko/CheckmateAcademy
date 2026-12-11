using CheckmateAcademy.Application.DTOs.Responses.Lessons.Slides.ContentSlide;
using CheckmateAcademy.Application.DTOs.Responses.Lessons.Slides.ExerciseSlide;

namespace CheckmateAcademy.Application.DTOs.Responses.Lessons;

public record LessonSlideResponse
{
    public string Title { get; init; } = string.Empty;
    public int Order { get; init; }
    public DateTime CreatedAt { get; init; }
    public string Type { get; init; } = string.Empty;
    public ContentSlideResponse? Content { get; init; }
    public ExerciseSlideResponse? Exercise { get; init; }
}
