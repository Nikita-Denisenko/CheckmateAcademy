using CheckmateAcademy.Application.DTOs.Requests.Bots;
using CheckmateAcademy.Application.DTOs.Responses.Bots;
using CheckmateAcademy.Application.Interfaces.Repositories;
using CheckmateAcademy.Application.Interfaces.Services;
using CheckmateAcademy.Domain.Entities;

namespace CheckmateAcademy.Application.Services
{
    public class BotService : IBotService
    {
        private readonly IBotRepository _botRepository;

        public BotService(IBotRepository botRepository)
        {
            _botRepository = botRepository
                ?? throw new ArgumentNullException(nameof(botRepository));
        }

        public async Task<List<BotResponse>> GetAllBotsAsync(
            CancellationToken ct = default)
        {
            var bots = await _botRepository.GetAllBotsAsync(ct);

            return bots.Select(ToResponse).ToList();
        }

        public async Task<BotResponse?> GetBotByIdAsync(
            int id,
            CancellationToken ct = default)
        {
            var bot = await _botRepository.GetBotByIdAsync(id, ct);

            return bot is null ? null : ToResponse(bot);
        }

        public async Task CreateBotAsync(
            CreateBotRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var id = await _botRepository.GetNextIdAsync(ct);

            var bot = new Bot(
                id,
                request.Name,
                request.Title,
                request.Quote,
                request.Description,
                request.AvatarPath,
                request.Rating,
                request.Level,
                request.EngineSkillLevel,
                request.SearchDepth,
                request.ThinkTimeMilliseconds);

            await _botRepository.CreateBotAsync(bot, ct);
        }

        public async Task UpdateBotAsync(
            UpdateBotRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var bot = await _botRepository.GetBotByIdAsync(request.Id, ct)
                ?? throw new InvalidOperationException("Bot not found.");

            bot.UpdateName(request.Name);
            bot.UpdateTitle(request.Title);
            bot.UpdateQuote(request.Quote);
            bot.UpdateDescription(request.Description);
            bot.UpdateAvatarPath(request.AvatarPath);
            bot.UpdateRating(request.Rating);
            bot.UpdateLevel(request.Level);
            bot.UpdateEngineSkillLevel(request.EngineSkillLevel);
            bot.UpdateSearchDepth(request.SearchDepth);
            bot.UpdateThinkTime(request.ThinkTimeMilliseconds);

            await _botRepository.UpdateBotAsync(bot, ct);
        }

        public async Task DeleteBotAsync(
            int id,
            CancellationToken ct = default)
        {
            await _botRepository.DeleteBotAsync(id, ct);
        }

        private static BotResponse ToResponse(Bot bot)
        {
            return new BotResponse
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
    }
}
