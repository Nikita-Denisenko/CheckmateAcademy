namespace CheckmateAcademy.Application.DataModels
{
    public record BotData
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Quote { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string AvatarPath { get; set; } = string.Empty;
        public int Rating { get; set; }
        public int Level { get; set; }
        public int EngineSkillLevel { get; set; }
        public int SearchDepth { get; set; }
        public int ThinkTimeMilliseconds { get; set; }
    }
}

