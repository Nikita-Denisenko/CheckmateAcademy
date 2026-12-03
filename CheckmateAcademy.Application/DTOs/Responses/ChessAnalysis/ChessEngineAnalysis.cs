namespace CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;

public sealed record ChessEngineAnalysis(
    string BestMove,
    int? CentipawnScore,
    int? MateIn,
    int Depth,
    IReadOnlyList<string> PrincipalVariation);
