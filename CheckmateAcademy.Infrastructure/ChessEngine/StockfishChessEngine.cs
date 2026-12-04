using CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;
using CheckmateAcademy.Application.Interfaces.ChessEngine;

namespace CheckmateAcademy.Infrastructure.ChessEngine
{
    public sealed class StockfishChessEngine : IChessEngine
    {
        private readonly StockfishClient _client;

        public StockfishChessEngine(StockfishClient client)
        {
            ArgumentNullException.ThrowIfNull(client);
            _client = client;
        }

        public async Task<ChessEngineAnalysis> AnalyzeAsync(
            string fen,
            int depth = 15,
            CancellationToken cancellationToken = default)
        {
            if (!_client.IsRunning)
                await _client.StartAsync(cancellationToken);

            var result = await _client.AnalyzeAsync(
                fen,
                depth,
                cancellationToken);

            return new ChessEngineAnalysis(
                result.BestMove,
                result.CentipawnScore,
                result.MateIn,
                result.Depth,
                result.PrincipalVariation);
        }

        public async Task<string> GetBestMoveForSkillAsync(
            string fen,
            int skillLevel,
            int thinkTimeMilliseconds,
            CancellationToken cancellationToken = default)
        {
            if (!_client.IsRunning)
                await _client.StartAsync(cancellationToken);

            return await _client.GetBestMoveForSkillAsync(
                fen,
                skillLevel,
                thinkTimeMilliseconds,
                cancellationToken);
        }

        public async IAsyncEnumerable<ChessAnalysisUpdate> AnalyzeContinuouslyAsync(
            string fen,
            int multiPv = 3,
            [System.Runtime.CompilerServices.EnumeratorCancellation]
            CancellationToken cancellationToken = default)
        {
            if (!_client.IsRunning)
                await _client.StartAsync(cancellationToken);

            await foreach (var update in _client.AnalyzeContinuouslyAsync(
                               fen,
                               multiPv,
                               cancellationToken))
            {
                var variations = update.Variations
                    .Select(variation => new ChessAnalysisVariation(
                        variation.MultiPv,
                        update.Depth,
                        NormalizeScore(variation.CentipawnScore, fen),
                        NormalizeMate(variation.MateIn, fen),
                        variation.BestMove,
                        variation.PrincipalVariation))
                    .ToArray();

                yield return new ChessAnalysisUpdate(
                    update.Depth,
                    variations);
            }
        }

        private static int? NormalizeScore(int? score, string fen)
        {
            if (!score.HasValue)
                return null;

            return IsBlackToMove(fen) ? -score.Value : score.Value;
        }

        private static int? NormalizeMate(int? mate, string fen)
        {
            if (!mate.HasValue)
                return null;

            return IsBlackToMove(fen) ? -mate.Value : mate.Value;
        }

        private static bool IsBlackToMove(string fen)
        {
            string[] parts = fen.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries);

            return parts.Length > 1 && parts[1] == "b";
        }
    }
}