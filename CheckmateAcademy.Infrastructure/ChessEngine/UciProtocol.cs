
namespace CheckmateAcademy.Infrastructure.ChessEngine;

public sealed class UciProtocol
{
    private readonly StockfishProcess _process;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private bool _initialized;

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
            if (_initialized)
                return;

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

    public async Task<string> GetBestMoveAsync(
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
            if (!_initialized)
            {
                throw new InvalidOperationException(
                    "Stockfish has not been initialized.");
            }

            await _process.WriteLineAsync(
                $"position fen {fen}",
                cancellationToken);

            await _process.WriteLineAsync(
                $"go depth {depth}",
                cancellationToken);

            while (true)
            {
                string? response = await _process.ReadLineAsync(
                    cancellationToken);

                if (response is null)
                {
                    throw new InvalidOperationException(
                        "Stockfish process terminated unexpectedly.");
                }

                if (!response.StartsWith(
                    "bestmove ",
                    StringComparison.Ordinal))
                {
                    continue;
                }

                string[] parts = response.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length < 2)
                {
                    throw new InvalidOperationException(
                        "Stockfish returned an invalid bestmove response.");
                }

                return parts[1];
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task WaitUntilReadyAsync(
        CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken);

        try
        {
            if (!_initialized)
            {
                throw new InvalidOperationException(
                    "Stockfish has not been initialized.");
            }

            await _process.WriteLineAsync("isready", cancellationToken);
            await WaitForResponseAsync("readyok", cancellationToken);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task WaitForResponseAsync(
        string expectedResponse,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            string? response = await _process.ReadLineAsync(
                cancellationToken);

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
}
