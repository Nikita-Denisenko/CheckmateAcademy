namespace CheckmateAcademy.Application.DataModels
{
    public class StudyMoveData
    {
        public int FromRow { get; set; }
        public int FromColumn { get; set; }
        public int ToRow { get; set; }
        public int ToColumn { get; set; }
        public string Type { get; set; } = null!;
        public string? Promotion { get; set; }
        public string Notation { get; set; } = null!;
        public string? Comment { get; set; }
    }
}
