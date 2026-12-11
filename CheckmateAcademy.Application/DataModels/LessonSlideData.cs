namespace CheckmateAcademy.Application.DataModels;

public record LessonSlideData
{
    public string Title { get; init; } = string.Empty;
    public int Order { get; init; } = 1;
    public DateTime CreatedAt { get; init; }
    public SlideContentData? SlideContentData { get; init; }
    public ExerciseData? ExerciseData { get; init; }
}
