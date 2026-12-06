using CheckmateAcademy.Domain.Entities.Chess;
using CheckmateAcademy.Domain.Enums;
using CheckmateAcademy.Domain.ValueObjects.Game;

namespace CheckmateAcademy.Domain.Entities
{
    public class StudyChapter
    {
        private readonly List<StudyMoveNode> _moves = [];

        public int Id { get; }
        public string Title { get; private set; }
        public int Order { get; private set; }
        public FenPosition InitialPosition { get; private set; }
        public ChessBoard ChessBoard { get; private set; }
        public IReadOnlyCollection<StudyMoveNode> Moves => _moves.AsReadOnly();

        public StudyChapter(
            int id,
            string title,
            int order,
            FenPosition initialPosition,
            IEnumerable<StudyMoveNode>? moves = null)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id));

            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Chapter title cannot be empty.", nameof(title));

            if (order <= 0)
                throw new ArgumentOutOfRangeException(nameof(order));

            ArgumentNullException.ThrowIfNull(initialPosition);

            Id = id;
            Title = title.Trim();
            Order = order;
            InitialPosition = initialPosition;
            ChessBoard = CreateBoard(initialPosition);

            if (moves is null)
                return;

            var nodes = moves.ToList();

            if (nodes.GroupBy(x => x.Id).Any(x => x.Count() > 1))
                throw new ArgumentException("Duplicate move node identifiers are not allowed.", nameof(moves));

            _moves.AddRange(nodes);
        }

        public void UpdateTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Chapter title cannot be empty.", nameof(title));

            Title = title.Trim();
        }

        public void UpdateInitialPosition(FenPosition initialPosition)
        {
            ArgumentNullException.ThrowIfNull(initialPosition);

            InitialPosition = initialPosition;
            ChessBoard = CreateBoard(initialPosition);
            _moves.Clear();
        }

        public void ChangeOrder(int order)
        {
            if (order <= 0)
                throw new ArgumentOutOfRangeException(nameof(order));

            Order = order;
        }

        public void RestoreBoard(IEnumerable<Move> moves)
        {
            ArgumentNullException.ThrowIfNull(moves);

            var board = CreateBoard(InitialPosition);

            foreach (var move in moves)
                board.MakeMove(move);

            ChessBoard = board;
        }

        public void AddMoveNode(StudyMoveNode node, int? parentNodeId = null)
        {
            ArgumentNullException.ThrowIfNull(node);

            if (FindNode(node.Id) is not null)
                throw new InvalidOperationException("A move node with this identifier already exists.");

            if (parentNodeId is null)
            {
                if (_moves.Any(x => x.Id == node.Id))
                    throw new InvalidOperationException("This move node already exists.");

                _moves.Add(node);
                return;
            }

            var parent = FindNode(parentNodeId.Value)
                ?? throw new InvalidOperationException("Parent move node not found.");

            parent.AddContinuation(node);
        }

        public void RemoveMoveBranch(int nodeId)
        {
            var root = _moves.FirstOrDefault(x => x.Id == nodeId);

            if (root is not null)
            {
                _moves.Remove(root);
                RestoreBoard([]);
                return;
            }

            if (RemoveContinuation(_moves, nodeId))
            {
                RestoreBoard([]);
                return;
            }

            throw new InvalidOperationException("Move branch not found.");
        }

        public StudyMoveNode? FindNode(int nodeId)
        {
            return FindNodeRecursive(_moves, nodeId);
        }

        public IReadOnlyList<StudyMoveNode> GetPathToNode(int nodeId)
        {
            var path = new List<StudyMoveNode>();

            return FindPath(_moves, nodeId, path)
                ? path.AsReadOnly()
                : throw new InvalidOperationException("Move node not found.");
        }

        public int GetNextMoveNodeId()
        {
            var ids = EnumerateNodes(_moves).Select(x => x.Id);
            return ids.Any() ? checked(ids.Max() + 1) : 1;
        }

        private static ChessBoard CreateBoard(FenPosition position)
        {
            var rights = CastlingRights.None;
            var availability = position.CastlingAvailability;

            if (availability.Contains('K'))
                rights |= CastlingRights.WhiteKingSide;

            if (availability.Contains('Q'))
                rights |= CastlingRights.WhiteQueenSide;

            if (availability.Contains('k'))
                rights |= CastlingRights.BlackKingSide;

            if (availability.Contains('q'))
                rights |= CastlingRights.BlackQueenSide;

            var chessPosition = new ChessPosition(
                position.SideToMove,
                rights,
                position.EnPassantTarget,
                position.HalfmoveClock,
                position.FullmoveNumber);

            return new ChessBoard(position.Setup, chessPosition);
        }

        private static StudyMoveNode? FindNodeRecursive(
            IEnumerable<StudyMoveNode> nodes,
            int nodeId)
        {
            foreach (var node in nodes)
            {
                if (node.Id == nodeId)
                    return node;

                var result = FindNodeRecursive(node.NextMoves, nodeId);

                if (result is not null)
                    return result;
            }

            return null;
        }

        private static bool RemoveContinuation(
            IEnumerable<StudyMoveNode> nodes,
            int nodeId)
        {
            foreach (var node in nodes)
            {
                if (node.NextMoves.Any(x => x.Id == nodeId))
                {
                    node.RemoveContinuation(nodeId);
                    return true;
                }

                if (RemoveContinuation(node.NextMoves, nodeId))
                    return true;
            }

            return false;
        }

        private static bool FindPath(
            IEnumerable<StudyMoveNode> nodes,
            int nodeId,
            List<StudyMoveNode> path)
        {
            foreach (var node in nodes)
            {
                path.Add(node);

                if (node.Id == nodeId)
                    return true;

                if (FindPath(node.NextMoves, nodeId, path))
                    return true;

                path.RemoveAt(path.Count - 1);
            }

            return false;
        }

        private static IEnumerable<StudyMoveNode> EnumerateNodes(
            IEnumerable<StudyMoveNode> nodes)
        {
            foreach (var node in nodes)
            {
                yield return node;

                foreach (var child in EnumerateNodes(node.NextMoves))
                    yield return child;
            }
        }
    }
}