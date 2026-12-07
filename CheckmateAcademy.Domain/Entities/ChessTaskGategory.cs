namespace CheckmateAcademy.Domain.Entities
{
    public class ChessTaskCategory
    {
        public int Id { get; private set; }
        public string Name { get; private set; }
        public string Description { get; private set; }
        public string ImagePath { get; private set; }

        public ChessTaskCategory(
            int id,
            string name,
            string description,
            string imagePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);
            ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);

            Id = id;
            Name = name;
            Description = description;
            ImagePath = imagePath;
        }

        public void Update(
            string name,
            string description,
            string imagePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);
            ArgumentException.ThrowIfNullOrWhiteSpace(imagePath);

            Name = name;
            Description = description;
            ImagePath = imagePath;
        }
    }
}