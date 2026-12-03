namespace CheckmateAcademy.Infrastructure.ChessEngine;

public sealed class StockfishClient : IAsyncDisposable
{
    private readonly StockfishProcess _process;
    private readonly UciProtocol _protocol;
    private readonly SemaphoreSlim _startSemaphore = new(1, 1);

    private bool _started;
    private bool _disposed;

    public bool IsRunning => _process.IsRunning;

    public StockfishClient(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);

        _process = new StockfishProcess(executablePath);
        _protocol = new UciProtocol(_process);
    }

    public async Task StartAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        await _startSemaphore.WaitAsync(cancellationToken);

        try
        {
            if (_started && IsRunning)
                return;

            await _process.StartAsync(cancellationToken);

            try
            {
                await _protocol.InitializeAsync(cancellationToken);
                _started = true;
            }
            catch
            {
                _process.Stop();
                throw;
            }
        }
        finally
        {
            _startSemaphore.Release();
        }
    }

    public async Task<UciAnalysisResult> AnalyzeAsync(
        string fen,
        int depth = 15,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!_started || !IsRunning)
        {
            throw new InvalidOperationException(
                "Stockfish has not been started.");
        }

        return await _protocol.AnalyzeAsync(
            fen,
            depth,
            cancellationToken);
    }

    public IAsyncEnumerable<UciAnalysisUpdate> AnalyzeContinuouslyAsync(
        string fen,
        int multiPv = 3,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!_started || !IsRunning)
        {
            throw new InvalidOperationException(
                "Stockfish has not been started.");
        }

        return _protocol.AnalyzeContinuouslyAsync(
            fen,
            multiPv,
            cancellationToken);
    }

    public async Task<string> GetBestMoveAsync(
        string fen,
        int depth = 15,
        CancellationToken cancellationToken = default)
    {
        var result = await AnalyzeAsync(fen, depth, cancellationToken);
        return result.BestMove;
    }

    public async Task StopAsync()
    {
        if (!_started && !IsRunning)
            return;

        await Task.Run(_process.Stop);
        _started = false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        await StopAsync();

        _disposed = true;
        _startSemaphore.Dispose();
    }
}