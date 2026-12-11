using CheckmateAcademy.Application.DTOs.Responses.Lessons;

namespace CheckmateAcademy.Application.DTOs.Responses.Courses;

public record LessonLearningResponse
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public int Order { get; init; }

    public int CurrentSlideOrder { get; init; }
    public int SlidesCount { get; init; }

    public LessonSlideResponse? CurrentSlide { get; init; }

    public bool HasPreviousSlide { get; init; }
    public bool HasNextSlide { get; init; }
}
