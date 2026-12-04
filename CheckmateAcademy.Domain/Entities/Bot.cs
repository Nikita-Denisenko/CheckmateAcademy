
using CheckmateAcademy.Domain.Common;

namespace CheckmateAcademy.Domain.Entities
{
    public class Bot
    {
        public int Id { get; }

        public string Name { get; private set; }

        public string Title { get; private set; }

        public string Quote { get; private set; }

        public string Description { get; private set; }

        public string AvatarPath { get; private set; }

        public int Rating { get; private set; }

        public int Level { get; private set; }

        public int EngineSkillLevel { get; private set; }

        public int SearchDepth { get; private set; }

        public int ThinkTimeMilliseconds { get; private set; }

        public Bot(
            int id,
            string name,
            string title,
            string quote,
            string description,
            string avatarPath,
            int rating,
            int level,
            int engineSkillLevel,
            int searchDepth,
            int thinkTimeMilliseconds)
        {
            DomainValidation.PositiveId(id, nameof(id));
            DomainValidation.NotEmptyString(name, nameof(name));
            DomainValidation.NotEmptyString(title, nameof(title));
            DomainValidation.NotEmptyString(quote, nameof(quote));
            DomainValidation.NotEmptyString(description, nameof(description));
            DomainValidation.NotEmptyString(avatarPath, nameof(avatarPath));

            ValidateRating(rating);
            ValidateLevel(level);
            ValidateEngineSkillLevel(engineSkillLevel);
            ValidateSearchDepth(searchDepth);
            ValidateThinkTime(thinkTimeMilliseconds);

            Id = id;
            Name = name;
            Title = title;
            Quote = quote;
            Description = description;
            AvatarPath = avatarPath;
            Rating = rating;
            Level = level;
            EngineSkillLevel = engineSkillLevel;
            SearchDepth = searchDepth;
            ThinkTimeMilliseconds = thinkTimeMilliseconds;
        }

        public void UpdateName(string name)
        {
            DomainValidation.NotEmptyString(name, nameof(name));
            Name = name;
        }

        public void UpdateTitle(string title)
        {
            DomainValidation.NotEmptyString(title, nameof(title));
            Title = title;
        }

        public void UpdateQuote(string quote)
        {
            DomainValidation.NotEmptyString(quote, nameof(quote));
            Quote = quote;
        }

        public void UpdateDescription(string description)
        {
            DomainValidation.NotEmptyString(description, nameof(description));
            Description = description;
        }

        public void UpdateAvatarPath(string avatarPath)
        {
            DomainValidation.NotEmptyString(avatarPath, nameof(avatarPath));
            AvatarPath = avatarPath;
        }

        public void UpdateRating(int rating)
        {
            ValidateRating(rating);
            Rating = rating;
        }

        public void UpdateLevel(int level)
        {
            ValidateLevel(level);
            Level = level;
        }

        public void UpdateEngineSkillLevel(int engineSkillLevel)
        {
            ValidateEngineSkillLevel(engineSkillLevel);
            EngineSkillLevel = engineSkillLevel;
        }

        public void UpdateSearchDepth(int searchDepth)
        {
            ValidateSearchDepth(searchDepth);
            SearchDepth = searchDepth;
        }

        public void UpdateThinkTime(int thinkTimeMilliseconds)
        {
            ValidateThinkTime(thinkTimeMilliseconds);
            ThinkTimeMilliseconds = thinkTimeMilliseconds;
        }

        private static void ValidateRating(int rating)
        {
            if (rating < 0 || rating > 2900)
                throw new ArgumentOutOfRangeException(
                    nameof(rating),
                    "Bot rating must be between 0 and 2900.");
        }

        private static void ValidateLevel(int level)
        {
            if (level < 1 || level > 5)
                throw new ArgumentOutOfRangeException(
                    nameof(level),
                    "Bot level must be between 1 and 5.");
        }

        private static void ValidateEngineSkillLevel(int engineSkillLevel)
        {
            if (engineSkillLevel < 0 || engineSkillLevel > 20)
                throw new ArgumentOutOfRangeException(
                    nameof(engineSkillLevel),
                    "Engine skill level must be between 0 and 20.");
        }

        private static void ValidateSearchDepth(int searchDepth)
        {
            if (searchDepth < 1 || searchDepth > 30)
                throw new ArgumentOutOfRangeException(
                    nameof(searchDepth),
                    "Search depth must be between 1 and 30.");
        }

        private static void ValidateThinkTime(int thinkTimeMilliseconds)
        {
            if (thinkTimeMilliseconds < 100 || thinkTimeMilliseconds > 60000)
                throw new ArgumentOutOfRangeException(
                    nameof(thinkTimeMilliseconds),
                    "Think time must be between 100 and 60000 milliseconds.");
        }
    }
}
