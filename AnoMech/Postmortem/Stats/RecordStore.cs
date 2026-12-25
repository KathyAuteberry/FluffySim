using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace AnoMech.Postmortem.Stats;

// Keeps the record in one local file. Changes are queued and written by a task of its own, so the
// framework thread never waits for the disk.
public sealed class RecordStore : IDisposable
{
    private readonly string path;
    private readonly Action<string> warn;
    private readonly Channel<(Action<RecordBook> Do, bool Saves)> changes = Channel.CreateUnbounded<(Action<RecordBook>, bool)>(new() { SingleReader = true });
    private readonly Lock guard = new();
    private readonly Task loop;
    private RecordBook book = new();
    private volatile int revision;
    private volatile string problem = "";
    private bool readOnly;

    public RecordStore(string path, Action<string> warn)
    {
        (this.path, this.warn) = (path, warn);
        loop = Task.Run(Loop);
    }

    // Goes up with every change, so a view knows when to look again.
    public int Revision => revision;
    // Why nothing is being saved, or empty.
    public string Problem => problem;

    public void Change(Action<RecordBook> change) => changes.Writer.TryWrite((change, true));

    public Task<T> Change<T>(Func<RecordBook, T> change) => Queue(change, true);

    // The copies set aside hold names too, and so does a file this version won't write to.
    public Task ForgetEveryone() => Change(b =>
    {
        b.ForgetEveryone();
        var folder = Path.GetDirectoryName(path)!;
        if (!Directory.Exists(folder)) return true;
        foreach (var copy in Directory.GetFiles(folder, Path.GetFileName(path) + ".broken-*").Append(path + ".new")) Delete(copy);
        if (readOnly && Delete(path)) (readOnly, problem) = (false, "");
        return true;
    });

    private bool Delete(string file)
    {
        try
        {
            File.Delete(file);
            return true;
        }
        catch (Exception e)
        {
            warn($"{Path.GetFileName(file)} could not be deleted: {e.Message}");
            return false;
        }
    }

    // After everything queued so far, on the store's own task.
    public Task<T> Ask<T>(Func<RecordBook, T> read) => Queue(read, false);

    private Task<T> Queue<T>(Func<RecordBook, T> change, bool saves)
    {
        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var queued = changes.Writer.TryWrite((b =>
        {
            try { done.SetResult(change(b)); }
            catch (Exception e) { done.SetException(e); }
        }, saves));
        if (!queued) done.SetCanceled();
        return done.Task;
    }

    // False while the book is being written; ask again on the next frame.
    public bool TryRead<T>(Func<RecordBook, T> read, out T result)
    {
        result = default!;
        if (!guard.TryEnter()) return false;
        try { result = read(book); }
        finally { guard.Exit(); }
        return true;
    }

    public void Dispose()
    {
        changes.Writer.TryComplete();
        try { loop.Wait(TimeSpan.FromSeconds(3)); }
        catch (AggregateException) { }
    }

    private async Task Loop()
    {
        Load();
        while (await changes.Reader.WaitToReadAsync().ConfigureAwait(false))
        {
            var changed = false;
            while (changes.Reader.TryRead(out var change))
            {
                lock (guard)
                {
                    try { change.Do(book); }
                    catch (Exception e) { warn($"A change to the raid record failed: {e}"); }
                }
                if (!change.Saves) continue;
                changed = true;
                revision++;
            }
            if (changed) Save();
        }
    }

    private sealed record VersionOnly(int Version);

    private void Load()
    {
        try
        {
            if (!File.Exists(path)) return;
            var text = File.ReadAllText(path);
            // Before anything else: a newer file need not fit this version's shape.
            if (JsonConvert.DeserializeObject<VersionOnly>(text)?.Version > RecordBook.CurrentVersion)
            {
                // Saving would drop whatever the newer version added.
                (readOnly, problem) = (true, "The raid record was written by a newer FluffySim. Update to use it; nothing is recorded until then.");
                return;
            }
            var read = JsonConvert.DeserializeObject<RecordBook>(text) ?? throw new JsonException("The file is empty.");
            read.Version = RecordBook.CurrentVersion;
            lock (guard) book = read;
        }
        catch (JsonException e)
        {
            var aside = $"{path}.broken-{DateTime.Now:yyyyMMdd-HHmmss}";
            warn($"The raid record can't be read and was set aside as {Path.GetFileName(aside)}: {e.Message}");
            try { File.Move(path, aside); }
            catch (Exception move) { Block(move); }
        }
        catch (Exception e) { Block(e); }
        finally { revision++; }
    }

    // Starting empty and saving would wipe a file that is only unreadable for the moment.
    private void Block(Exception e)
    {
        (readOnly, problem) = (true, "The raid record could not be opened, so nothing is recorded. The Dalamud log has the error.");
        warn($"Opening the raid record failed: {e}");
    }

    private void Save()
    {
        if (readOnly) return;
        try
        {
            string text;
            lock (guard) text = JsonConvert.SerializeObject(book, Formatting.None);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var next = path + ".new";
            using (var stream = new FileStream(next, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(Encoding.UTF8.GetBytes(text));
                stream.Flush(true);
            }
            File.Move(next, path, true);
            problem = "";
        }
        catch (Exception e)
        {
            if (problem == "") warn($"Saving the raid record failed: {e}");
            problem = "The raid record could not be saved. The Dalamud log has the error.";
        }
    }
}
