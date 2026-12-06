namespace CheckmateAcademy.Application.DataModels
{
    public record StudyChapterData
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public int Order { get; set; }
        public FenPositionData InitialPosition { get; set; } = null!;
        public List<StudyMoveNodeData> Moves { get; set; } = [];
    }
}