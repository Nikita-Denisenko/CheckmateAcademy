namespace CheckmateAcademy.Application.DTOs.Requests.ChessTaskCategories
{
    public record CreateChessTaskCategoryRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
    }
}
