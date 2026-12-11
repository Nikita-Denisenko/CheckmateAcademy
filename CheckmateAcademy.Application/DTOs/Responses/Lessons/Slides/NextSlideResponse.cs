using CheckmateAcademy.Application.DTOs.Responses.Courses;

namespace CheckmateAcademy.Application.DTOs.Responses.Lessons.Slides;

public record NextSlideResponse
{
    public LessonLearningResponse Lesson { get; init; } = null!;
    public bool IsLessonCompleted { get; init; }
    public bool IsCourseCompleted { get; init; }
}
