using CheckmateAcademy.Application.DTOs.Requests.Bots;
using CheckmateAcademy.Application.DTOs.Responses.Bots;

namespace CheckmateAcademy.Application.Interfaces.Services
{
    public interface IBotService
    {
        Task<List<BotResponse>> GetAllBotsAsync(CancellationToken ct = default);
        Task<BotResponse?> GetBotByIdAsync(int id, CancellationToken ct = default);
        Task CreateBotAsync(CreateBotRequest request, CancellationToken ct = default);
        Task UpdateBotAsync(UpdateBotRequest request, CancellationToken ct = default);
        Task DeleteBotAsync(int id, CancellationToken ct = default);
    }
}
