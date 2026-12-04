using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;

namespace CheckmateAcademy.Infrastructure.Mappers
{
    public static class BotMapper
    {
        public static BotData ToData(Bot bot)
        {
            ArgumentNullException.ThrowIfNull(bot);

            return new BotData
            {
                Id = bot.Id,
                Name = bot.Name,
                Title = bot.Title,
                Quote = bot.Quote,
                Description = bot.Description,
                AvatarPath = bot.AvatarPath,
                Rating = bot.Rating,
                Level = bot.Level,
                EngineSkillLevel = bot.EngineSkillLevel,
                SearchDepth = bot.SearchDepth,
                ThinkTimeMilliseconds = bot.ThinkTimeMilliseconds
            };
        }

        public static Bot ToDomain(BotData botData)
        {
            ArgumentNullException.ThrowIfNull(botData);

            return new Bot(
                botData.Id,
                botData.Name,
                botData.Title,
                botData.Quote,
                botData.Description,
                botData.AvatarPath,
                botData.Rating,
                botData.Level,
                botData.EngineSkillLevel,
                botData.SearchDepth,
                botData.ThinkTimeMilliseconds);
        }
    }
}
