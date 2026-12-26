namespace SimBoost.Core;

public interface ISettingAdapter
{
    /// <summary>Null se il bersaglio non esiste più.</summary>
    string? Read(SettingTarget target);

    void Write(SettingTarget target, string value);
}

public interface IProcessTable
{
    ProcessIdentity? Find(int pid);
}

/// <summary>Fa ripartire il ripristino al prossimo accesso.</summary>
public interface IRestoreTrigger
{
    void Register();
    void Remove();
}

public enum ApplyResult { Applied, AlreadySet, Skipped, TargetGone, ChangedByOthers, Failed }

public enum RestoreResult { Restored, Unchanged, TargetGone, ChangedByOthers, Failed }

public sealed record RestoreItem(SettingTarget Target, RestoreResult Result, string? Detail = null);

/// <summary>Unico punto da cui passa ogni modifica: prima il journal, poi il sistema.</summary>
public sealed class ChangeManager(
    JournalStore store, IReadOnlyDictionary<string, ISettingAdapter> adapters,
    IProcessTable processes, IRestoreTrigger trigger)
{
    private readonly Lock _lock = new();

    public IReadOnlyList<JournalEntry> Pending
    {
        get { lock (_lock) return store.Load(); }
    }

    public string? Warning => store.Warning;

    /// <param name="onlyFrom">Se dato, la prima modifica avviene solo partendo da questo valore.</param>
    public ApplyResult Apply(SettingTarget target, string value, string? onlyFrom = null)
    {
        lock (_lock)
        {
            var entries = store.Load();
            var index = entries.FindIndex(e => e.Target == target);
            var before = entries.ToList();
            string? current;
            try
            {
                current = Alive(target) ? adapters[target.Kind].Read(target) : null;
                if (current is null) return ApplyResult.TargetGone;

                var entry = index < 0 ? null : entries[index];
                if (entry is not null && current != entry.Applied && current != entry.Previous)
                    return ApplyResult.ChangedByOthers;
                if (current == value) return ApplyResult.AlreadySet;
                if (entry is null && onlyFrom is not null && current != onlyFrom) return ApplyResult.Skipped;

                if (entry is null) entries.Add(new(target, current, value, current));
                else entries[index] = entry with { Applied = value, Previous = current };
                trigger.Register();
                store.Save(entries);
                adapters[target.Kind].Write(target, value);
                return ApplyResult.Applied;
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                Forget(target, before);
                return ApplyResult.Failed;
            }
        }
    }

    // Se la modifica non è avvenuta, il journal torna com'era; nel dubbio resta la voce.
    private void Forget(SettingTarget target, List<JournalEntry> before)
    {
        try
        {
            var written = store.Load().FirstOrDefault(e => e.Target == target);
            if (written is not null && adapters[target.Kind].Read(target) == written.Applied) return;
            store.Save(before);
            if (before.Count == 0) trigger.Remove();
        }
        catch (Exception e) when (e is not OutOfMemoryException) { }
    }

    /// <summary>Registra un valore che il sistema ha copiato da una nostra modifica (priorità ereditata).</summary>
    public bool Adopt(SettingTarget target, string original, string applied)
    {
        lock (_lock)
        {
            var entries = store.Load();
            if (entries.Any(e => e.Target == target)) return false;
            try
            {
                if (!Alive(target) || adapters[target.Kind].Read(target) != applied) return false;
                entries.Add(new(target, original, applied, applied));
                trigger.Register();
                store.Save(entries);
                return true;
            }
            catch (Exception e) when (e is not OutOfMemoryException) { return false; }
        }
    }

    public IReadOnlyList<RestoreItem> RestoreAll() => Restore(_ => true);

    public IReadOnlyList<RestoreItem> Restore(Func<JournalEntry, bool> which)
    {
        lock (_lock)
        {
            var entries = store.Load();
            var results = new List<RestoreItem>();
            // RunOnce si consuma prima di eseguire: se ci interrompono, al prossimo accesso si riprova.
            if (entries.Count > 0) TryRegister();
            foreach (var entry in entries.Where(which).Reverse().ToList())
            {
                var item = Restore(entry);
                results.Add(item);
                if (item.Result == RestoreResult.Failed) continue;
                entries.Remove(entry);
                store.Save(entries);
            }
            if (entries.Count == 0) trigger.Remove();
            return results;
        }
    }

    // Un ripristino non si ferma perché la voce di avvio non si può scrivere.
    private void TryRegister()
    {
        try { trigger.Register(); }
        catch (Exception e) when (e is not OutOfMemoryException) { }
    }

    private RestoreItem Restore(JournalEntry entry)
    {
        var target = entry.Target;
        try
        {
            if (!Alive(target)) return new(target, RestoreResult.TargetGone);
            var adapter = adapters[target.Kind];
            var current = adapter.Read(target);
            if (current is null) return new(target, RestoreResult.TargetGone);
            if (current == entry.Original) return new(target, RestoreResult.Unchanged);
            if (current != entry.Applied && current != entry.Previous)
                return new(target, RestoreResult.ChangedByOthers, $"Ora vale {current}: lasciato così.");
            adapter.Write(target, entry.Original);
            return new(target, RestoreResult.Restored);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return new(target, RestoreResult.Failed, e.Message);
        }
    }

    private bool Alive(SettingTarget target) =>
        target.Process is not { } expected || processes.Find(expected.Pid)?.Matches(expected) == true;
}
