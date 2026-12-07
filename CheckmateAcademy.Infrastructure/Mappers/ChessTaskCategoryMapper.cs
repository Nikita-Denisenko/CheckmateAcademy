using CheckmateAcademy.Application.DataModels;
using CheckmateAcademy.Domain.Entities;

namespace CheckmateAcademy.Infrastructure.Mappers
{
    public static class ChessTaskCategoryMapper
    {
        public static ChessTaskCategoryData ToData(ChessTaskCategory category)
        {
            return new ChessTaskCategoryData
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                ImagePath = category.ImagePath
            };
        }

        public static ChessTaskCategory ToDomain(ChessTaskCategoryData data)
        {
            return new ChessTaskCategory(
                data.Id,
                data.Name,
                data.Description,
                data.ImagePath);
        }
    }
}
