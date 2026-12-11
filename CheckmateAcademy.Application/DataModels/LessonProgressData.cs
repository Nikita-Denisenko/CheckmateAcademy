namespace CheckmateAcademy.Application.DataModels;

public record LessonProgressData
{
    public int LessonId { get; init; }
    public int ReceivedPoints { get; init; }
    public int TotalPoints { get; init; }
    public int CompletedSlides { get; init; }
    public int TotalSlides { get; init; }

    public LessonProgressData(
        int lessonId,
        int receivedPoints,
        int totalPoints,
        int completedSlides,
        int totalSlides)
    {
        LessonId = lessonId;
        ReceivedPoints = receivedPoints;
        TotalPoints = totalPoints;
        CompletedSlides = completedSlides;
        TotalSlides = totalSlides;
    }
}
