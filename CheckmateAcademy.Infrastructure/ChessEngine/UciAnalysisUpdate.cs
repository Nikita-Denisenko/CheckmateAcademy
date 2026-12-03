namespace CheckmateAcademy.Infrastructure.ChessEngine;

public sealed record UciAnalysisVariation(
    int MultiPv,
    int? CentipawnScore,
    int? MateIn,
    string BestMove,
    IReadOnlyList<string> PrincipalVariation);

public sealed record UciAnalysisUpdate(
    int Depth,
    IReadOnlyList<UciAnalysisVariation> Variations);
