using PFWolf.Editor.Data;
using PFWolf.Editor.Editing;

namespace PFWolf.Tests;

/// <summary>Pictures opened in another program: written, watched, a save reported once, stopped</summary>
public class ExternalArtEditsTests
{
    private string _folder = "";

    [SetUp]
    public void MakeFolder() => _folder = Path.Combine(Path.GetTempPath(), "pfwolf-external-tests-" + Guid.NewGuid().ToString("N"));

    [TearDown]
    public void RemoveFolder()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    /// <summary>Timers that go off when the test says, so a slow machine can't let the quiet time run out between saves</summary>
    private sealed class HandRunTimers : TimeProvider
    {
        private readonly List<HandRunTimer> _timers = [];

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new HandRunTimer(() => callback(state));
            lock (_timers)
                _timers.Add(timer);
            return timer;
        }

        public int Waiting { get { lock (_timers) return _timers.Count(timer => timer.Waiting); } }

        /// <summary>Every timer still waiting goes off, once</summary>
        public void RunOut()
        {
            List<HandRunTimer> due;
            lock (_timers)
                due = _timers.Where(timer => timer.Waiting).ToList();
            foreach (var timer in due)
                timer.GoOff();
        }

        private sealed class HandRunTimer(Action callback) : ITimer
        {
            private int _done;

            public bool Waiting => Volatile.Read(ref _done) == 0;

            public void GoOff()
            {
                if (Interlocked.Exchange(ref _done, 1) == 0)
                    callback();
            }

            public bool Change(TimeSpan dueTime, TimeSpan period) => false;

            public void Dispose() => Interlocked.Exchange(ref _done, 1);

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }

    [Test]
    public void A_Save_In_The_Other_Program_Is_Reported_Once_Things_Go_Quiet()
    {
        // Arrange
        var timers = new HandRunTimers();
        using var edits = new ExternalArtEdits(_folder, action => action(), timers);
        var saved = new List<ExternalArt>();
        edits.Saved += (_, art) => saved.Add(art);      // only from RunOut, on this thread
        var art = edits.Start(ArtKind.Sprite, "garda1", () => [1, 2, 3]);

        // Act: saved three times in a row, as some programs do
        for (int i = 0; i < 3; i++)
        {
            File.WriteAllBytes(art.FilePath, [4, 5, (byte)i]);
            File.SetLastWriteTimeUtc(art.FilePath, DateTime.UtcNow.AddSeconds(i + 1));
        }
        Assert.That(() => timers.Waiting, Is.EqualTo(1).After(30_000, 20), "the watcher noticed, and one timer runs however many changes it saw");
        var savedWhileBusy = saved.Count;
        timers.RunOut();
        Thread.Sleep(100);
        timers.RunOut();        // the watcher telling of the same save late reports nothing more

        // Assert
        Assert.That(savedWhileBusy, Is.Zero, "reported before things went quiet");
        Assert.That(art.FilePath, Is.EqualTo(Path.Combine(_folder, "sprite-GARDA1.png")));
        Assert.That(saved, Is.EqualTo(new[] { art }));
        Assert.That(ExternalArtEdits.Read(art), Is.EqualTo(new byte[] { 4, 5, 2 }));
    }

    [Test]
    public void Opening_It_Again_Keeps_What_Was_Drawn_And_Stopping_Removes_The_File()
    {
        // Arrange
        using var edits = new ExternalArtEdits(_folder, action => action());
        var art = edits.Start(ArtKind.Texture, "WALL", () => [1]);
        File.WriteAllBytes(art.FilePath, [2]);

        // Act
        var again = edits.Start(ArtKind.Texture, "WALL", () => [3]);
        var drawn = File.ReadAllBytes(art.FilePath);
        edits.Stop(again);

        // Assert
        Assert.That(again, Is.EqualTo(art));
        Assert.That(drawn, Is.EqualTo(new byte[] { 2 }));
        Assert.That(File.Exists(art.FilePath), Is.False);
        Assert.That(edits.Watched, Is.Empty);
    }
}
