using CheckmateAcademy.Application.DTOs.Responses.Courses;

namespace CheckmateAcademy.Application.DTOs.Responses.Lessons.Slides.ContentSlide
{
    public record ContentSlideResponse
    {
        public IReadOnlyList<ContentBlockResponse> Blocks { get; init; } = [];
        public ContentSlideResponse(
            string title, 
            int order,
            DateTime createdAt, 
            IReadOnlyList<ContentBlockResponse> blocks
            )
        {
            Blocks = blocks;
        }
    }
}
