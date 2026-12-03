namespace CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;

public sealed record ChessGameAnalysisResponse(
    int GameId,
    IReadOnlyList<ChessPositionAnalysisResponse> Positions);
