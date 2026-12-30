using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

/// Ties the cat and its settings window together. They are two processes, because Windows only gives back the memory of a window like that, and of the
/// graphics driver it loads, when the process ends. Each side tells the other what changed, one line at a time, and nothing else, so two changes at once
/// don't undo each other. Only the cat's side writes the files.
sealed class Link
{
    const string Word = "say";
    readonly Model model; readonly TextReader from; readonly TextWriter to; readonly Action<Action> post; readonly Timer soon; int waiting;
    readonly Dictionary<string, string> known = new Dictionary<string, string>();       // what the other side has
    Task writing = Task.CompletedTask; volatile bool over;
    public event Action<string> Said; public event Action Ended;

    /// `post` runs something on the thread that owns the model. Everything here belongs to that thread, except the reading and writing itself.
    public Link(Model m, TextReader from, TextWriter to, Action<Action> post) { model = m; this.from = from; this.to = to; this.post = post; soon = new Timer(_ => post(() => { waiting = 0; Send(); })); }

    /// Waits for the first line, which holds everything. False if there is nobody on the other side.
    public bool First() { var d = Read(); if (d == null) return false; Take(d); return true; }
    public void Start() => new Thread(() =>
    {
        while (Read() is Dictionary<string, string> d) post(() => Take(d));
        over = true; post(() => Ended?.Invoke());
    }) { IsBackground = true, Name = "link" }.Start();

    /// Dragging a slider changes something with every pixel. This is quick enough to look immediate, and doesn't fall behind.
    public void Soon() { if (Interlocked.Exchange(ref waiting, 1) == 0) soon.Change(15, Timeout.Infinite); }
    /// Sends this part once more, although it looks the same: a language file can be replaced by a newer one.
    public void Again(string part) => known.Remove(part);
    public void Send(string word = null)
    {
        if (over) return;
        var d = model.State().Where(p => !known.TryGetValue(p.Key, out var o) || o != p.Value).ToDictionary(p => p.Key, p => p.Value);
        foreach (var p in d) known[p.Key] = p.Value;
        if (word != null) d[Word] = word; if (d.Count == 0) return;
        string line = Json().Serialize(d);      // written on the side, because the other half may still be starting
        writing = writing.ContinueWith(_ => { if (!over) try { to.WriteLine(line); to.Flush(); } catch (Exception e) when (e is IOException || e is ObjectDisposedException) { over = true; } }, TaskScheduler.Default);
    }
    /// Waits until everything is on its way.
    public void Finish() => writing.Wait(2000);

    Dictionary<string, string> Read()
    {
        try { return from.ReadLine() is string s ? Json().Deserialize<Dictionary<string, string>>(s) : null; }
        catch (Exception e) when (e is IOException || e is ObjectDisposedException || e is ArgumentException || e is InvalidOperationException) { return null; }
    }
    void Take(Dictionary<string, string> d)
    {
        d.TryGetValue(Word, out var word); d.Remove(Word);
        if (d.Count > 0) { model.Take(d); foreach (var p in model.State()) if (d.ContainsKey(p.Key)) known[p.Key] = p.Value; }
        if (word != null) Said?.Invoke(word);
    }
    static JavaScriptSerializer Json() => new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
}
