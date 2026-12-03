namespace CheckmateAcademy.Application.DTOs.Requests.ChessAnalysis;

public sealed record AnalyzePositionRequest(
    string Fen,
    int Depth = 15);
