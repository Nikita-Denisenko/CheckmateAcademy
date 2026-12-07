namespace CheckmateAcademy.Application.DataModels;

public record ChessTaskCategoryData
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string ImagePath { get; init; } = string.Empty;
}
