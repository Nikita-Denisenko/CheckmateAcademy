using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities
{
    public class ChessTask
    {
        public int Id { get; private set; }
        public string Title { get; private set; }
        public string Description { get; private set; }
        public ChessBoard StartPosition { get; private set; }

        private readonly List<ExerciseSolutionMove> _solution = [];
        public IReadOnlyCollection<ExerciseSolutionMove> Solution =>
            _solution.AsReadOnly();

        public int CategoryId { get; private set; }

        public ChessTask(
            int id,
            string title,
            string description,
            ChessBoard startPosition,
            IEnumerable<ExerciseSolutionMove> solution,
            int categoryId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);
            ArgumentNullException.ThrowIfNull(startPosition);
            ArgumentNullException.ThrowIfNull(solution);

            if (categoryId <= 0)
                throw new ArgumentOutOfRangeException(nameof(categoryId));

            Id = id;
            Title = title;
            Description = description;
            StartPosition = startPosition;
            CategoryId = categoryId;

            _solution.AddRange(solution);

            if (_solution.Count == 0)
                throw new ArgumentException("Task solution cannot be empty.");
        }
    }
}
