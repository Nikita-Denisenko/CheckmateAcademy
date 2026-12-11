namespace CheckmateAcademy.Application.DTOs.Responses.Courses;

public record OpenLessonResponse
{
    public LessonLearningResponse Lesson { get; init; } = null!;
}
