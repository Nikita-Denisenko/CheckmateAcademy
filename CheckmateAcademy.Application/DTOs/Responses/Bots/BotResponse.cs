namespace CheckmateAcademy.Application.DTOs.Responses.Bots
{
    public sealed class BotResponse
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string Quote { get; init; } = string.Empty;
        public string Description { get; init; } = string.Empty;
        public string AvatarPath { get; init; } = string.Empty;
        public int Rating { get; init; }
        public int Level { get; init; }
        public int EngineSkillLevel { get; init; }
        public int SearchDepth { get; init; }
        public int ThinkTimeMilliseconds { get; init; }
    }
}
