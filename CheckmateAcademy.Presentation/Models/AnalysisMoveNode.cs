using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CheckmateAcademy.Presentation.Models
{
    public enum AnalysisMoveSource
    {
        MainLine,
        User,
        Engine
    }

    public sealed class AnalysisMoveNode : INotifyPropertyChanged
    {
        private int _depth;
        private double? _evaluation;
        private int? _mateIn;
        private bool _isSelected;

        public string? UciMove { get; }
        public string? SanMove { get; }
        public string Fen { get; }
        public AnalysisMoveSource Source { get; }
        public AnalysisMoveNode? Parent { get; }
        public ObservableCollection<AnalysisMoveNode> Children { get; } = [];

        public int Depth
        {
            get => _depth;
            set => SetProperty(ref _depth, value);
        }

        public double? Evaluation
        {
            get => _evaluation;
            set => SetProperty(ref _evaluation, value);
        }

        public int? MateIn
        {
            get => _mateIn;
            set => SetProperty(ref _mateIn, value);
        }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        public bool IsRoot => Parent is null;
        public bool IsMainLine => Source == AnalysisMoveSource.MainLine;
        public bool IsUserVariation => Source == AnalysisMoveSource.User;
        public bool IsEngineVariation => Source == AnalysisMoveSource.Engine;

        public int Ply { get; }
        public int MoveNumber => (Ply + 1) / 2;

        public string DisplayText =>
            UciMove is null
                ? "Начальная позиция"
                : $"{MoveNumber}{(Ply % 2 == 1 ? "." : "...")} {SanMove}";

        public event PropertyChangedEventHandler? PropertyChanged;

        public AnalysisMoveNode(string fen)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fen);

            Fen = fen;
            Ply = 0;
            Source = AnalysisMoveSource.MainLine;
        }

        private AnalysisMoveNode(
            AnalysisMoveNode parent,
            string uciMove,
            string sanMove,
            string fen,
            AnalysisMoveSource source)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(uciMove);
            ArgumentException.ThrowIfNullOrWhiteSpace(sanMove);
            ArgumentException.ThrowIfNullOrWhiteSpace(fen);

            Parent = parent;
            UciMove = uciMove;
            SanMove = sanMove;
            Fen = fen;
            Source = source;
            Ply = parent.Ply + 1;
        }

        public AnalysisMoveNode AddChild(
            string uciMove,
            string sanMove,
            string fen,
            AnalysisMoveSource source)
        {
            AnalysisMoveNode? existingNode = Children.FirstOrDefault(
                node => node.UciMove == uciMove);

            if (existingNode is not null)
                return existingNode;

            AnalysisMoveNode node = new(
                this,
                uciMove,
                sanMove,
                fen,
                source);

            Children.Add(node);

            return node;
        }

        public IReadOnlyList<AnalysisMoveNode> GetPathFromRoot()
        {
            List<AnalysisMoveNode> path = [];
            AnalysisMoveNode current = this;

            while (current.Parent is not null)
            {
                path.Add(current);
                current = current.Parent;
            }

            path.Reverse();
            return path;
        }

        public IReadOnlyList<AnalysisMoveNode> GetMainLine()
        {
            List<AnalysisMoveNode> result = [];
            AnalysisMoveNode current = this;

            while (current.Children.Count > 0)
            {
                AnalysisMoveNode? next = current.Children.FirstOrDefault(
                    node => node.Source == AnalysisMoveSource.MainLine);

                if (next is null)
                    break;

                result.Add(next);
                current = next;
            }

            return result;
        }

        private void SetProperty<T>(
            ref T field,
            T value,
            [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return;

            field = value;

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}