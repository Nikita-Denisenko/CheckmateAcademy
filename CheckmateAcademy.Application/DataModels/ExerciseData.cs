namespace CheckmateAcademy.Application.DataModels;

public record ExerciseData
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Fen { get; set; } = string.Empty;
    public List<string> Solution { get; set; } = [];
    public int Points { get; set; } = 1;
}
