
using CheckmateAcademy.Domain.ValueObjects.Courses;

namespace CheckmateAcademy.Domain.Entities;

public class UserCourse
{
    public int UserId { get; }
    public int CourseId { get; }
    public CourseProgress Progress { get; private set; } = null!;
    public DateTime? LastAccessedAt { get; private set; }

    public UserCourse(
        int userId,
        int courseId,
        CourseProgress progress,
        DateTime? lastAccessedAt)
    {
        if (userId <= 0)
            throw new ArgumentException(
                "User ID must be greater than zero.",
                nameof(userId));

        if (courseId <= 0)
            throw new ArgumentException(
                "Course ID must be greater than zero.",
                nameof(courseId));

        ArgumentNullException.ThrowIfNull(progress);

        UserId = userId;
        CourseId = courseId;
        Progress = progress;
        LastAccessedAt = lastAccessedAt;
    }

    public void UpdateProgress(CourseProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        Progress = progress;
        RegisterActivity();
    }

    public void RegisterActivity()
    {
        LastAccessedAt = DateTime.UtcNow;
    }
}
