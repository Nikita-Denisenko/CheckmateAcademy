namespace CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;

public sealed record ChessAnalysisUpdate(
    int Depth,
    IReadOnlyList<ChessAnalysisVariation> Variations);
