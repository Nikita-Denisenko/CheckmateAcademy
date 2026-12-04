namespace CheckmateAcademy.Infrastructure.ChessEngine
{
    public sealed class UciProtocol
    {
        private readonly StockfishProcess _process;
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        private bool _initialized;

        private readonly record struct SearchReadResult(
            string? Line,
            bool Cancelled);

        public UciProtocol(StockfishProcess process)
        {
            ArgumentNullException.ThrowIfNull(process);
            _process = process;
        }

        public async Task InitializeAsync(
            CancellationToken cancellationToken = default)
        {
            await _semaphore.WaitAsync(cancellationToken);

            try
            {
                if (_initialized && _process.IsRunning)
                    return;

                _initialized = false;

                await _process.WriteLineAsync("uci", cancellationToken);
                await WaitForResponseAsync("uciok", cancellationToken);

                await _process.WriteLineAsync("isready", cancellationToken);
                await WaitForResponseAsync("readyok", cancellationToken);

                _initialized = true;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async Task StopAsync()
        {
            await _semaphore.WaitAsync();

            try
            {
                _initialized = false;
                _process.Stop();
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async Task<UciAnalysisResult> AnalyzeAsync(
            string fen,
            int depth = 15,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fen);

            if (depth < 1)
                throw new ArgumentOutOfRangeException(nameof(depth));

            await _semaphore.WaitAsync(cancellationToken);

            try
            {
                EnsureInitialized();
                cancellationToken.ThrowIfCancellationRequested();

                await _process.WriteLineAsync($"position fen {fen}");
                await _process.WriteLineAsync($"go depth {depth}");

                int? centipawnScore = null;
                int? mateIn = null;
                int currentDepth = 0;
                IReadOnlyList<string> principalVariation = [];

                bool searchActive = true;

                try
                {
                    while (true)
                    {
                        var read = await ReadSearchLineAsync(
                            cancellationToken);

                        if (read.Cancelled)
                        {
                            searchActive = false;
                            cancellationToken.ThrowIfCancellationRequested();
                        }

                        string? response = read.Line;

                        if (response is null)
                        {
                            _initialized = false;

                            throw new InvalidOperationException(
                                "Stockfish process terminated unexpectedly.");
                        }

                        if (response.StartsWith("info ", StringComparison.Ordinal))
                        {
                            ParseInfo(
                                response,
                                ref centipawnScore,
                                ref mateIn,
                                ref currentDepth,
                                ref principalVariation);

                            continue;
                        }

                        if (!response.StartsWith("bestmove ", StringComparison.Ordinal))
                            continue;

                        string[] parts = response.Split(
                            ' ',
                            StringSplitOptions.RemoveEmptyEntries);

                        if (parts.Length < 2)
                        {
                            throw new InvalidOperationException(
                                "Stockfish returned an invalid bestmove response.");
                        }

                        searchActive = false;

                        return new UciAnalysisResult(
                            parts[1],
                            centipawnScore,
                            mateIn,
                            currentDepth,
                            principalVariation);
                    }
                }
                finally
                {
                    if (searchActive)
                        await StopSearchAndDrainAsync();
                }
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async Task<string> GetBestMoveForSkillAsync(
            string fen,
            int skillLevel,
            int thinkTimeMilliseconds,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fen);

            if (skillLevel is < 0 or > 20)
                throw new ArgumentOutOfRangeException(nameof(skillLevel));

            if (thinkTimeMilliseconds < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(thinkTimeMilliseconds));
            }

            await _semaphore.WaitAsync(cancellationToken);

            try
            {
                EnsureInitialized();
                cancellationToken.ThrowIfCancellationRequested();

                await _process.WriteLineAsync(
                    $"setoption name Skill Level value {skillLevel}");

                await _process.WriteLineAsync("isready");

                await WaitForResponseAsync(
                    "readyok",
                    cancellationToken);

                await _process.WriteLineAsync($"position fen {fen}");
                await _process.WriteLineAsync($"go movetime {thinkTimeMilliseconds}");

                bool searchActive = true;

                try
                {
                    while (true)
                    {
                        var read = await ReadSearchLineAsync(
                            cancellationToken);

                        if (read.Cancelled)
                        {
                            searchActive = false;
                            cancellationToken.ThrowIfCancellationRequested();
                        }

                        string? response = read.Line;

                        if (response is null)
                        {
                            _initialized = false;

                            throw new InvalidOperationException(
                                "Stockfish process terminated unexpectedly.");
                        }

                        if (!response.StartsWith("bestmove ", StringComparison.Ordinal))
                            continue;

                        string[] parts = response.Split(
                            ' ',
                            StringSplitOptions.RemoveEmptyEntries);

                        if (parts.Length < 2 || parts[1] == "(none)")
                        {
                            throw new InvalidOperationException(
                                "Stockfish could not find a legal move.");
                        }

                        searchActive = false;
                        return parts[1];
                    }
                }
                finally
                {
                    if (searchActive)
                        await StopSearchAndDrainAsync();
                }
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async IAsyncEnumerable<UciAnalysisUpdate> AnalyzeContinuouslyAsync(
            string fen,
            int multiPv = 3,
            [System.Runtime.CompilerServices.EnumeratorCancellation]
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(fen);

            if (multiPv < 1 || multiPv > 10)
                throw new ArgumentOutOfRangeException(nameof(multiPv));

            await _semaphore.WaitAsync(cancellationToken);

            try
            {
                EnsureInitialized();
                cancellationToken.ThrowIfCancellationRequested();

                await _process.WriteLineAsync(
                    $"setoption name MultiPV value {multiPv}");

                await _process.WriteLineAsync("isready");

                await WaitForResponseAsync(
                    "readyok",
                    cancellationToken);

                await _process.WriteLineAsync($"position fen {fen}");
                await _process.WriteLineAsync("go infinite");

                var iterations =
                    new Dictionary<int, Dictionary<int, UciAnalysisVariation>>();

                int lastPublishedDepth = 0;
                bool searchActive = true;

                try
                {
                    while (true)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var read = await ReadSearchLineAsync(
                            cancellationToken);

                        if (read.Cancelled)
                        {
                            searchActive = false;
                            cancellationToken.ThrowIfCancellationRequested();
                        }

                        string? response = read.Line;

                        if (response is null)
                        {
                            _initialized = false;

                            throw new InvalidOperationException(
                                "Stockfish process terminated unexpectedly.");
                        }

                        if (!response.StartsWith("info ", StringComparison.Ordinal))
                            continue;

                        var parsed = ParseMultiPvInfo(response);

                        if (parsed is null)
                            continue;

                        var info = parsed.Value;

                        if (!iterations.TryGetValue(
                            info.Depth,
                            out var depthVariations))
                        {
                            depthVariations = [];
                            iterations[info.Depth] = depthVariations;
                        }

                        depthVariations[info.MultiPv] = info.Variation;

                        if (info.Depth <= lastPublishedDepth)
                            continue;

                        if (Enumerable.Range(1, multiPv)
                            .Any(index => !depthVariations.ContainsKey(index)))
                        {
                            continue;
                        }

                        var variations = Enumerable.Range(1, multiPv)
                            .Select(index => depthVariations[index])
                            .ToArray();

                        lastPublishedDepth = info.Depth;

                        yield return new UciAnalysisUpdate(
                            info.Depth,
                            variations);

                        foreach (var oldDepth in iterations.Keys
                            .Where(depth => depth < lastPublishedDepth)
                            .ToArray())
                        {
                            iterations.Remove(oldDepth);
                        }
                    }
                }
                finally
                {
                    if (searchActive)
                        await StopSearchAndDrainAsync();
                }
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public async Task<string> GetBestMoveAsync(
            string fen,
            int depth = 15,
            CancellationToken cancellationToken = default)
        {
            var result = await AnalyzeAsync(
                fen,
                depth,
                cancellationToken);

            return result.BestMove;
        }

        public async Task WaitUntilReadyAsync(
            CancellationToken cancellationToken = default)
        {
            await _semaphore.WaitAsync(cancellationToken);

            try
            {
                EnsureInitialized();

                await _process.WriteLineAsync(
                    "isready",
                    cancellationToken);

                await WaitForResponseAsync(
                    "readyok",
                    cancellationToken);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        private async Task<SearchReadResult> ReadSearchLineAsync(
            CancellationToken cancellationToken)
        {
            Task<string?> pendingRead = _process.ReadLineAsync();

            try
            {
                string? response = await pendingRead.WaitAsync(
                    cancellationToken);

                return new SearchReadResult(response, false);
            }
            catch (OperationCanceledException)
            {
                await StopSearchAndDrainAsync(pendingRead);

                return new SearchReadResult(null, true);
            }
        }

        private async Task StopSearchAndDrainAsync(
            Task<string?>? pendingRead = null)
        {
            try
            {
                await _process.WriteLineAsync("stop");

                string? response = pendingRead is null
                    ? await _process.ReadLineAsync()
                    : await pendingRead;

                while (response is not null &&
                       !response.StartsWith("bestmove ", StringComparison.Ordinal))
                {
                    response = await _process.ReadLineAsync();
                }

                if (response is null)
                {
                    throw new InvalidOperationException(
                        "Stockfish did not return bestmove after stop.");
                }
            }
            catch
            {
                _initialized = false;
                _process.Stop();
                throw;
            }
        }

        private void EnsureInitialized()
        {
            if (!_initialized || !_process.IsRunning)
            {
                _initialized = false;

                throw new InvalidOperationException(
                    "Stockfish has not been initialized.");
            }
        }

        private static (
            int Depth,
            int MultiPv,
            UciAnalysisVariation Variation)? ParseMultiPvInfo(
            string response)
        {
            if (string.IsNullOrWhiteSpace(response))
                return null;

            string[] parts = response.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2 || parts[0] != "info")
                return null;

            int depth = 0;
            int multiPv = 1;
            int? centipawnScore = null;
            int? mateIn = null;
            bool hasBound = false;
            IReadOnlyList<string> principalVariation = [];

            for (int i = 1; i < parts.Length; i++)
            {
                switch (parts[i])
                {
                    case "depth" when i + 1 < parts.Length:
                        int.TryParse(parts[++i], out depth);
                        break;

                    case "multipv" when i + 1 < parts.Length:
                        int.TryParse(parts[++i], out multiPv);
                        break;

                    case "score" when i + 2 < parts.Length:
                        string scoreType = parts[++i];
                        string scoreValue = parts[++i];

                        if (scoreType == "cp" &&
                            int.TryParse(scoreValue, out int cp))
                        {
                            centipawnScore = cp;
                            mateIn = null;
                        }
                        else if (scoreType == "mate" &&
                                 int.TryParse(scoreValue, out int mate))
                        {
                            mateIn = mate;
                            centipawnScore = null;
                        }

                        break;

                    case "lowerbound":
                    case "upperbound":
                        hasBound = true;
                        break;

                    case "pv":
                        principalVariation = parts
                            .Skip(i + 1)
                            .ToArray();

                        i = parts.Length;
                        break;
                }
            }

            if (depth <= 0 ||
                multiPv <= 0 ||
                principalVariation.Count == 0 ||
                hasBound)
            {
                return null;
            }

            return (
                depth,
                multiPv,
                new UciAnalysisVariation(
                    multiPv,
                    centipawnScore,
                    mateIn,
                    principalVariation[0],
                    principalVariation));
        }

        private static void ParseInfo(
            string response,
            ref int? centipawnScore,
            ref int? mateIn,
            ref int depth,
            ref IReadOnlyList<string> principalVariation)
        {
            string[] parts = response.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries);

            for (int i = 1; i < parts.Length; i++)
            {
                switch (parts[i])
                {
                    case "depth" when i + 1 < parts.Length:
                        if (int.TryParse(parts[i + 1], out int parsedDepth))
                            depth = parsedDepth;
                        break;

                    case "score" when i + 2 < parts.Length:
                        if (parts[i + 1] == "cp" &&
                            int.TryParse(parts[i + 2], out int cp))
                        {
                            centipawnScore = cp;
                            mateIn = null;
                        }
                        else if (parts[i + 1] == "mate" &&
                                 int.TryParse(parts[i + 2], out int mate))
                        {
                            mateIn = mate;
                            centipawnScore = null;
                        }

                        break;

                    case "pv":
                        principalVariation = parts
                            .Skip(i + 1)
                            .ToArray();

                        return;
                }
            }
        }

        private async Task WaitForResponseAsync(
            string expectedResponse,
            CancellationToken cancellationToken)
        {
            while (true)
            {
                Task<string?> pendingRead = _process.ReadLineAsync();

                string? response;

                try
                {
                    response = await pendingRead.WaitAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    try
                    {
                        await DrainUntilResponseAsync(
                            expectedResponse,
                            pendingRead);
                    }
                    catch
                    {
                        _initialized = false;
                        _process.Stop();
                        throw;
                    }

                    throw;
                }

                if (response is null)
                {
                    throw new InvalidOperationException(
                        "Stockfish process terminated unexpectedly.");
                }

                if (response.Equals(
                    expectedResponse,
                    StringComparison.Ordinal))
                {
                    return;
                }
            }
        }

        private async Task DrainUntilResponseAsync(
            string expectedResponse,
            Task<string?> pendingRead)
        {
            string? response = await pendingRead;

            while (response is not null &&
                   !response.Equals(
                       expectedResponse,
                       StringComparison.Ordinal))
            {
                response = await _process.ReadLineAsync();
            }

            if (response is null)
            {
                throw new InvalidOperationException(
                    $"Stockfish did not return {expectedResponse} after cancellation.");
            }
        }
    }
}