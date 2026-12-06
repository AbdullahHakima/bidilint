namespace BidiLint;

internal interface IChangeWaiter
{
    bool Wait(CancellationToken cancellation);
}

// Re-runs a lint until the waiter stops or cancellation is requested.
// The first run happens immediately.
internal static class WatchLoop
{
    public static int Run(
        Func<int> lint,
        IChangeWaiter changes,
        TextWriter stdout,
        CancellationToken cancellation)
    {
        var code = lint();
        while (!cancellation.IsCancellationRequested && changes.Wait(cancellation))
        {
            stdout.WriteLine();
            stdout.WriteLine("---");
            code = lint();
        }

        return code;
    }
}

internal sealed class FileChangeWaiter : IChangeWaiter, IDisposable
{
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(150);

    private readonly ManualResetEventSlim _changed = new(initialState: false);
    private readonly List<FileSystemWatcher> _watchers = new();
    private readonly string? _ignoredPath;
    private readonly object _gate = new();
    private Timer? _debounce;
    private bool _disposed;

    public FileChangeWaiter(IEnumerable<string> paths, string workingDirectory, string? outputPath)
    {
        _ignoredPath = ResolveIgnored(outputPath, workingDirectory);
        foreach (var path in paths)
        {
            var full = Path.IsPathRooted(path)
                ? Path.GetFullPath(path)
                : Path.GetFullPath(Path.Combine(workingDirectory, path));
            var directory = Directory.Exists(full) ? full : Path.GetDirectoryName(full);
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory)) continue;

            var watcher = new FileSystemWatcher(directory)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true,
            };
            watcher.Changed += OnChanged;
            watcher.Created += OnChanged;
            watcher.Deleted += OnChanged;
            watcher.Renamed += OnRenamed;
            _watchers.Add(watcher);
        }
    }

    public bool Wait(CancellationToken cancellation)
    {
        try
        {
            var signaled = WaitHandle.WaitAny(new[] { _changed.WaitHandle, cancellation.WaitHandle });
            if (signaled != 0 || cancellation.IsCancellationRequested) return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }

        _changed.Reset();
        return true;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _debounce?.Dispose();
            foreach (var watcher in _watchers)
                watcher.Dispose();
            _watchers.Clear();
        }

        _changed.Dispose();
    }

    private void OnRenamed(object sender, RenamedEventArgs args) => Schedule(args.FullPath);

    private void OnChanged(object sender, FileSystemEventArgs args) => Schedule(args.FullPath);

    private void Schedule(string? fullPath)
    {
        if (fullPath is not null && IsIgnored(fullPath)) return;

        lock (_gate)
        {
            if (_disposed) return;
            _debounce?.Dispose();
            _debounce = new Timer(
                _ =>
                {
                    try
                    {
                        _changed.Set();
                    }
                    catch (ObjectDisposedException)
                    {
                        // The waiter was disposed while the debounce was in flight.
                    }
                },
                null,
                Debounce,
                Timeout.InfiniteTimeSpan);
        }
    }

    private bool IsIgnored(string fullPath)
    {
        if (fullPath.EndsWith(".bidilint-tmp", StringComparison.Ordinal)) return true;
        return _ignoredPath is not null &&
            string.Equals(Path.GetFullPath(fullPath), _ignoredPath, StringComparison.Ordinal);
    }

    private static string? ResolveIgnored(string? outputPath, string workingDirectory)
    {
        if (string.IsNullOrWhiteSpace(outputPath) || outputPath == "-") return null;
        try
        {
            return Path.IsPathRooted(outputPath)
                ? Path.GetFullPath(outputPath)
                : Path.GetFullPath(Path.Combine(workingDirectory, outputPath));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }
}
