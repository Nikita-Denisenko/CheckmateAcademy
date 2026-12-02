
using System.Diagnostics;

namespace CheckmateAcademy.Infrastructure.ChessEngine;

public sealed class StockfishProcess : IDisposable
{
    private readonly string _executablePath;
    private Process? _process;

    public bool IsRunning =>
        _process is { HasExited: false };

    public StockfishProcess(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        _executablePath = executablePath;
    }

    public async Task StartAsync(
        CancellationToken cancellationToken = default)
    {
        if (IsRunning)
            return;

        if (!File.Exists(_executablePath))
        {
            throw new FileNotFoundException(
                "Stockfish executable was not found.",
                _executablePath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = _executablePath,
            WorkingDirectory = Path.GetDirectoryName(_executablePath)!,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        _process = new Process
        {
            StartInfo = startInfo,
            EnableRaisingEvents = true
        };

        try
        {
            if (!_process.Start())
                throw new InvalidOperationException("Failed to start Stockfish.");

            await Task.CompletedTask.WaitAsync(cancellationToken);
        }
        catch
        {
            _process.Dispose();
            _process = null;
            throw;
        }
    }

    public async Task WriteLineAsync(
        string command,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command);

        if (!IsRunning)
            throw new InvalidOperationException("Stockfish is not running.");

        await _process!.StandardInput.WriteLineAsync(
            command.AsMemory(),
            cancellationToken);

        await _process.StandardInput.FlushAsync(cancellationToken);
    }

    public async Task<string?> ReadLineAsync(
        CancellationToken cancellationToken = default)
    {
        if (!IsRunning)
            throw new InvalidOperationException("Stockfish is not running.");

        return await _process!.StandardOutput.ReadLineAsync(
            cancellationToken);
    }

    public void Stop()
    {
        if (!IsRunning)
            return;

        _process!.StandardInput.WriteLine("quit");
        _process.StandardInput.Flush();

        if (!_process.WaitForExit(3000))
            _process.Kill(entireProcessTree: true);

        _process.Dispose();
        _process = null;
    }

    public void Dispose()
    {
        Stop();
    }
}
