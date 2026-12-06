
using CheckmateAcademy.Domain.Common;

namespace CheckmateAcademy.Domain.Entities
{
    public class Study
    {
        private readonly List<StudyChapter> _chapters = [];

        public int Id { get; }
        public int UserId { get; }
        public string Name { get; private set; }
        public string? Description { get; private set; }
        public IReadOnlyCollection<StudyChapter> Chapters => _chapters.AsReadOnly();

        public Study(
            int id,
            int userId,
            string name,
            string? description,
            IEnumerable<StudyChapter>? chapters = null)
        {
            DomainValidation.PositiveId(id, nameof(id));
            DomainValidation.PositiveId(userId, nameof(userId));
            DomainValidation.NotEmptyString(name, nameof(name));

            Id = id;
            UserId = userId;
            Name = name.Trim();
            Description = NormalizeDescription(description);

            if (chapters is null)
                return;

            var items = chapters.ToList();

            if (items.GroupBy(x => x.Id).Any(x => x.Count() > 1))
                throw new ArgumentException("Duplicate chapter identifiers are not allowed.", nameof(chapters));

            if (items.GroupBy(x => x.Order).Any(x => x.Count() > 1))
                throw new ArgumentException("Duplicate chapter orders are not allowed.", nameof(chapters));

            _chapters.AddRange(items.OrderBy(x => x.Order));
        }

        public void UpdateInfo(string name, string? description)
        {
            DomainValidation.NotEmptyString(name, nameof(name));

            Name = name.Trim();
            Description = NormalizeDescription(description);
        }

        public void AddChapter(StudyChapter chapter)
        {
            ArgumentNullException.ThrowIfNull(chapter);

            if (_chapters.Any(x => x.Id == chapter.Id))
                throw new InvalidOperationException("A chapter with this identifier already exists.");

            if (_chapters.Any(x => x.Order == chapter.Order))
                throw new InvalidOperationException("A chapter with this order already exists.");

            _chapters.Add(chapter);
            NormalizeChapterOrders();
        }

        public void RemoveChapter(int chapterId)
        {
            StudyChapter chapter = GetChapter(chapterId);

            StudyChapter? firstChapter = _chapters
                .OrderBy(x => x.Order)
                .FirstOrDefault();

            if (firstChapter?.Id == chapter.Id)
                throw new InvalidOperationException("The first chapter cannot be deleted.");

            _chapters.Remove(chapter);
            NormalizeChapterOrders();
        }

        public StudyChapter GetChapter(int chapterId)
        {
            return _chapters.FirstOrDefault(x => x.Id == chapterId)
                ?? throw new InvalidOperationException("Chapter not found.");
        }

        private void NormalizeChapterOrders()
        {
            var ordered = _chapters.OrderBy(x => x.Order).ToList();

            for (var index = 0; index < ordered.Count; index++)
                ordered[index].ChangeOrder(index + 1);

            _chapters.Clear();
            _chapters.AddRange(ordered);
        }

        private static string? NormalizeDescription(string? description)
        {
            return string.IsNullOrWhiteSpace(description)
                ? null
                : description.Trim();
        }
    }
}
