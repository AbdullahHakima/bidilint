using Xunit;

namespace BidiLint.Tests;

public class WatchTests
{
    [Fact]
    public void WatchLoop_LintsAgainAfterAChange()
    {
        var runs = 0;
        var stdout = new StringWriter();
        var code = WatchLoop.Run(
            () => ++runs == 1 ? ExitCodes.Findings : ExitCodes.Ok,
            new ScriptedWaiter(1),
            stdout,
            CancellationToken.None);

        Assert.Equal(2, runs);
        Assert.Equal(ExitCodes.Ok, code);
        Assert.Contains("---", stdout.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void WatchLoop_StopsWhenCancelledBeforeTheNextChange()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var runs = 0;
        var code = WatchLoop.Run(
            () =>
            {
                runs++;
                return ExitCodes.Ok;
            },
            new ScriptedWaiter(5),
            new StringWriter(),
            cancellation.Token);

        Assert.Equal(1, runs);
        Assert.Equal(ExitCodes.Ok, code);
    }

    [Fact]
    public async Task FileChangeWaiter_WakesWhenALocaleFileIsWritten()
    {
        var root = Path.Combine(Path.GetTempPath(), "bidilint-watch-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var waiter = new FileChangeWaiter(new[] { root }, root, outputPath: null);
            var waiting = Task.Run(() => waiter.Wait(CancellationToken.None));
            await Task.Delay(50);
            await File.WriteAllTextAsync(Path.Combine(root, "en.json"), """{ "a": "A" }""");

            var completed = await Task.WhenAny(waiting, Task.Delay(TimeSpan.FromSeconds(5)));
            Assert.Same(waiting, completed);
            Assert.True(await waiting);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private sealed class ScriptedWaiter : IChangeWaiter
    {
        private int _remaining;

        public ScriptedWaiter(int remaining) => _remaining = remaining;

        public bool Wait(CancellationToken cancellation)
        {
            if (cancellation.IsCancellationRequested || _remaining <= 0) return false;
            _remaining--;
            return true;
        }
    }
}
