using CheckmateAcademy.Application.DTOs.Requests.ChessAnalysis;
using CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;

namespace CheckmateAcademy.Application.Interfaces.Services;

public interface IChessAnalysisService
{
    Task<ChessEngineAnalysis> AnalyzePositionAsync(
        AnalyzePositionRequest request,
        CancellationToken cancellationToken = default);

    Task<ChessGameAnalysisResponse> AnalyzeGameAsync(
        AnalyzeGameRequest request,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<ChessAnalysisUpdate> AnalyzePositionContinuouslyAsync(
        AnalyzePositionRequest request,
        int multiPv = 3,
        CancellationToken cancellationToken = default);
}
