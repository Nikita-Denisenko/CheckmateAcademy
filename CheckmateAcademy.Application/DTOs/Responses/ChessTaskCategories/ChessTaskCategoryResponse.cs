namespace CheckmateAcademy.Application.DTOs.Responses.ChessTaskCategories
{
    public record ChessTaskCategoryResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public int TasksCount { get; set; }
    }
}
