
namespace CheckmateAcademy.Domain.ValueObjects.Game
{
    public sealed class PgnGame
    {
        public IReadOnlyDictionary<string, string> Headers { get; }

        public IReadOnlyList<string> Moves { get; }

        public string Result { get; }

        public PgnGame(
            IReadOnlyDictionary<string, string> headers,
            IEnumerable<string> moves,
            string result)
        {
            ArgumentNullException.ThrowIfNull(headers);
            ArgumentNullException.ThrowIfNull(moves);
            ArgumentException.ThrowIfNullOrWhiteSpace(result);

            Headers = new Dictionary<string, string>(headers);
            Moves = moves.ToList().AsReadOnly();
            Result = result;
        }
    }
}

