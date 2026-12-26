namespace SimBoost.Core;

public enum SessionAction { None, Start, End }

/// <summary>La sessione finisce solo se nessun gioco resta aperto per tutta l'attesa (launcher e riavvii).</summary>
public sealed class SessionTracker(TimeSpan grace)
{
    private bool _active;
    private DateTime? _lostAt;

    public SessionAction Tick(bool gameRunning, DateTime now)
    {
        if (gameRunning)
        {
            _lostAt = null;
            if (_active) return SessionAction.None;
            _active = true;
            return SessionAction.Start;
        }
        if (!_active) return SessionAction.None;
        _lostAt ??= now;
        if (now - _lostAt < grace) return SessionAction.None;
        (_active, _lostAt) = (false, null);
        return SessionAction.End;
    }
}

public static class RestoreCommand
{
    /// <summary>Avvio con Windows, solo icona.</summary>
    public static string Tray(string executable) => $"\"{executable}\" --tray";

    public static string Build(string executable)
    {
        var command = $"\"{executable}\" --restore";
        // Limite documentato per le voci Run e RunOnce.
        return command.Length <= 260
            ? command
            : throw new InvalidOperationException("Il percorso di SimBoost è troppo lungo: spostalo in una cartella più corta.");
    }
}
