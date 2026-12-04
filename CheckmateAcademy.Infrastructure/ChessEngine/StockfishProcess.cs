using System.Diagnostics;

namespace CheckmateAcademy.Infrastructure.ChessEngine
{
    public sealed class StockfishProcess : IDisposable
    {
        private readonly string _executablePath;
        private Process? _process;

        public bool IsRunning
        {
            get
            {
                try
                {
                    return _process is { HasExited: false };
                }
                catch
                {
                    return false;
                }
            }
        }

        public StockfishProcess(string executablePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
            _executablePath = executablePath;
        }

        public Task StartAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (IsRunning)
                return Task.CompletedTask;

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

            var process = new Process
            {
                StartInfo = startInfo,
                EnableRaisingEvents = true
            };

            try
            {
                if (!process.Start())
                {
                    throw new InvalidOperationException(
                        "Failed to start Stockfish.");
                }

                process.BeginErrorReadLine();
                _process = process;

                cancellationToken.ThrowIfCancellationRequested();

                return Task.CompletedTask;
            }
            catch
            {
                try
                {
                    if (!process.HasExited)
                        process.Kill(entireProcessTree: true);
                }
                catch
                {
                }

                process.Dispose();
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

        public Task<string?> ReadLineAsync()
        {
            if (!IsRunning)
                throw new InvalidOperationException("Stockfish is not running.");

            return _process!.StandardOutput.ReadLineAsync();
        }

        public void Stop()
        {
            var process = _process;
            _process = null;

            if (process is null)
                return;

            try
            {
                if (!process.HasExited)
                {
                    try
                    {
                        process.StandardInput.WriteLine("quit");
                        process.StandardInput.Flush();
                    }
                    catch
                    {
                    }

                    if (!process.WaitForExit(3000))
                        process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                try
                {
                    if (!process.HasExited)
                        process.Kill(entireProcessTree: true);
                }
                catch
                {
                }
            }
            finally
            {
                process.Dispose();
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
