namespace SimBoost.Core;

/// <summary>Senza gioco, la lettura completa dei processi serve solo se ne è partito o finito uno.</summary>
public sealed class IdleGate(TimeSpan maxAge)
{
    private HashSet<int> _seen = [];
    private DateTime _last = DateTime.MinValue;

    public void Invalidate() => _last = DateTime.MinValue;

    public bool ShouldScan(IReadOnlyCollection<int> pids, bool active, DateTime now)
    {
        if (!active && now - _last < maxAge && _seen.SetEquals(pids)) return false;
        (_seen, _last) = (pids.ToHashSet(), now);
        return true;
    }
}
