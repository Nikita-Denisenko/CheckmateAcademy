namespace CheckmateAcademy.Infrastructure.ChessEngine;

public sealed class StockfishClient : IAsyncDisposable
{
    private readonly StockfishProcess _process;
    private readonly UciProtocol _protocol;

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

    public async Task<string> GetBestMoveAsync(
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

        return await _protocol.GetBestMoveAsync(
            fen,
            depth,
            cancellationToken);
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
    }
}
