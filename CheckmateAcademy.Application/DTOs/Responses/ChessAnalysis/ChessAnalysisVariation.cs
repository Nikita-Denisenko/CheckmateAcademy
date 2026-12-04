namespace CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis
{
    public sealed record ChessAnalysisVariation(
        int MultiPv,
        int Depth,
        int? CentipawnScore,
        int? MateIn,
        string BestMove,
        IReadOnlyList<string> PrincipalVariation);
}