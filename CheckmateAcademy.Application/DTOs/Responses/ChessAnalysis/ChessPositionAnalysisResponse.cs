namespace CheckmateAcademy.Application.DTOs.Responses.ChessAnalysis;

public sealed record ChessPositionAnalysisResponse(
    int Ply,
    string Fen,
    string? PlayedMove,
    ChessEngineAnalysis Analysis);
