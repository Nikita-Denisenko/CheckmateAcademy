namespace CheckmateAcademy.Application.DataModels;

public record CourseProgressData
{
    public int UserId { get; init; }
    public int CourseId { get; init; }
    public List<LessonProgressData> LessonProgress { get; init; } = [];
    public DateTime? LastAccessedAt { get; init; }

    public CourseProgressData(
        int userId,
        int courseId,
        List<LessonProgressData> lessonProgress,
        DateTime? lastAccessedAt)
    {
        UserId = userId;
        CourseId = courseId;
        LessonProgress = lessonProgress;
        LastAccessedAt = lastAccessedAt;
    }
}