namespace CheckmateAcademy.Application.DTOs.Responses.ChessTaskCategories
{
    public record ChessTaskCategoriesResponse
    {
        public List<ChessTaskCategoryResponse> Categories { get; set; } = [];
    }
}
