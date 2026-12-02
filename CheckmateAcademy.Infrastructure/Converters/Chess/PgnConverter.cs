
using CheckmateAcademy.Domain.ValueObjects.Game;
using System.Text;
using System.Text.RegularExpressions;

namespace CheckmateAcademy.Infrastructure.Converters.Chess;

public static partial class PgnConverter
{
    private static readonly HashSet<string> ValidResults =
    [
        "1-0",
        "0-1",
        "1/2-1/2",
        "*"
    ];

    public static string ToPgn(PgnGame game)
    {
        ArgumentNullException.ThrowIfNull(game);

        if (!ValidResults.Contains(game.Result))
            throw new ArgumentException("Invalid PGN result.", nameof(game));

        var result = new StringBuilder();

        foreach (var header in game.Headers)
        {
            string value = header.Value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"");

            result.Append('[')
                .Append(header.Key)
                .Append(" \"")
                .Append(value)
                .AppendLine("\"]");
        }

        if (game.Headers.Count > 0)
            result.AppendLine();

        for (int i = 0; i < game.Moves.Count; i++)
        {
            if (i % 2 == 0)
            {
                result.Append(i / 2 + 1)
                    .Append(". ");
            }

            result.Append(game.Moves[i]);

            if (i < game.Moves.Count - 1)
                result.Append(' ');
        }

        if (game.Moves.Count > 0)
            result.Append(' ');

        result.Append(game.Result);

        return result.ToString();
    }

    public static PgnGame FromPgn(string pgn)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pgn);

        var headers = new Dictionary<string, string>();

        string movetext = HeaderRegex().Replace(
            pgn,
            match =>
            {
                headers[match.Groups[1].Value] =
                    match.Groups[2].Value
                        .Replace("\\\"", "\"")
                        .Replace("\\\\", "\\");

                return string.Empty;
            });

        movetext = CommentRegex().Replace(movetext, " ");
        movetext = BraceCommentRegex().Replace(movetext, " ");
        movetext = VariationRegex().Replace(movetext, " ");
        movetext = NagRegex().Replace(movetext, " ");

        string[] tokens = movetext.Split(
            [' ', '\t', '\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries);

        var moves = new List<string>();
        string result = "*";

        foreach (string originalToken in tokens)
        {
            string token = originalToken.Trim();

            if (token.Length == 0)
                continue;

            if (ValidResults.Contains(token))
            {
                result = token;
                break;
            }

            token = MoveNumberPrefixRegex().Replace(token, string.Empty);

            if (token.Length == 0 || token == "...")
                continue;

            if (ValidResults.Contains(token))
            {
                result = token;
                break;
            }

            moves.Add(token);
        }

        if (headers.TryGetValue("Result", out string? headerResult) &&
            ValidResults.Contains(headerResult))
        {
            if (result == "*")
                result = headerResult;
        }

        return new PgnGame(headers, moves, result);
    }

    [GeneratedRegex(@"^\s*\[([A-Za-z0-9_]+)\s+""((?:\\.|[^""])*)""\]\s*$",
        RegexOptions.Multiline)]
    private static partial Regex HeaderRegex();

    [GeneratedRegex(@"\{[^}]*\}")]
    private static partial Regex BraceCommentRegex();

    [GeneratedRegex(@";[^\r\n]*")]
    private static partial Regex CommentRegex();

    [GeneratedRegex(@"\([^()]*\)")]
    private static partial Regex VariationRegex();

    [GeneratedRegex(@"\$\d+")]
    private static partial Regex NagRegex();

    [GeneratedRegex(@"^\d+\.(?:\.\.)?")]
    private static partial Regex MoveNumberPrefixRegex();
}
