using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities;

public class Exercise
{
    private readonly List<ExerciseSolutionMove> _solution = [];

    public int Id { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public ChessBoardSetup StartPosition { get; private set; }
    public int Points { get; private set; }

    public IReadOnlyCollection<ExerciseSolutionMove> Solution =>
        _solution.AsReadOnly();

    public Exercise(
        int id,
        string title,
        string description,
        ChessBoardSetup startPosition,
        IEnumerable<ExerciseSolutionMove> solution,
        int points = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(startPosition);
        ArgumentNullException.ThrowIfNull(solution);

        if (points <= 0)
            throw new ArgumentOutOfRangeException(nameof(points));

        Id = id;
        Title = title;
        Description = description;
        StartPosition = startPosition;
        Points = points;

        _solution.AddRange(solution);
    }
}
