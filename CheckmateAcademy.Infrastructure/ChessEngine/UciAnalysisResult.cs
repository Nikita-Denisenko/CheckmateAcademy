namespace CheckmateAcademy.Infrastructure.ChessEngine;

public sealed record UciAnalysisResult(
    string BestMove,
    int? CentipawnScore,
    int? MateIn,
    int Depth,
    IReadOnlyList<string> PrincipalVariation);

