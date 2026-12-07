namespace CheckmateAcademy.Application.DTOs.Requests.ChessTaskCategories
{
    public record UpdateChessTaskCategoryRequest
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
    }
}
