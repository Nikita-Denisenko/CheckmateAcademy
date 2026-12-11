namespace CheckmateAcademy.Application.DTOs.Responses.Lessons.Slides.ExerciseSlide;

public record ExerciseSlideResponse
{
    public int ExerciseId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Fen { get; init; } = string.Empty;
    public int Points { get; init; }
}
