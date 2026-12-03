namespace CheckmateAcademy.Application.DTOs.Requests.ChessAnalysis;

public sealed record AnalyzeGameRequest(
    int GameId,
    int Depth = 15);
