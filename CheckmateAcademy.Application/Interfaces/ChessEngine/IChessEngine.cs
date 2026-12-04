
using CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;

namespace CheckmateAcademy.Application.Interfaces.ChessEngine
{
    public interface IChessEngine
    {
        Task<ChessEngineAnalysis> AnalyzeAsync(
            string fen,
            int depth = 15,
            CancellationToken cancellationToken = default);

        Task<string> GetBestMoveForSkillAsync(
            string fen,
            int skillLevel,
            int thinkTimeMilliseconds,
            CancellationToken cancellationToken = default);

        IAsyncEnumerable<ChessAnalysisUpdate> AnalyzeContinuouslyAsync(
            string fen,
            int multiPv = 3,
            CancellationToken cancellationToken = default);
    }
}
