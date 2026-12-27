namespace SimBoost.Core;

public sealed record GuideStep(string Title, string Text);

/// <summary>La misura un passo alla volta: cosa fare adesso, in una frase.</summary>
public static class MeasureGuide
{
    private const int Total = 2 * Comparison.RunsPerSide;

    /// <summary>L'eseguibile del gioco aperto: quello confermato, altrimenti il più grande in memoria.</summary>
    public static string? PickGame(IReadOnlyList<GameCandidate> running, AppConfig config) => running
        .OrderByDescending(c => config.ExecutableFor(c.Game) is { } confirmed && WinPath.Same(confirmed, c.Process.Path!))
        .ThenByDescending(c => c.Process.MemoryBytes)
        .FirstOrDefault()?.Process.Name;

    public static GuideStep Next(Comparison comparison, string? openGame, bool realMode)
    {
        var done = comparison.Runs.Count;
        if (done >= Total)
            return new("Confronto completo.", "Il risultato è qui sotto. Per rifarlo premi \"Ricomincia da capo\".");
        if (done > 0 && openGame is not null && !openGame.Equals(comparison.Game, StringComparison.OrdinalIgnoreCase))
            return new("È aperto un altro gioco.", $"Il confronto in corso è su {comparison.Game}: apri quello, oppure ricomincia da capo.");

        var step = $"Prova {done + 1} di {Total}";
        if (openGame is null)
            return new($"{step}: apri il gioco.", "Vai in pista: SimBoost lo riconosce da sola.");

        var live = comparison.NextSide == 'B';
        if (realMode != live)
        {
            var mode = live ? "Attivo" : "Simulazione";
            return new($"{step}: scegli {mode}.",
                $"Chiudi il gioco, scegli {mode} in alto e riaprilo. Se confronti un'altra cosa, cambia solo quella.");
        }
        return new($"{step}: tutto pronto.", "Vai in pista e premi Ctrl+Alt+M. Stessa pista, auto e meteo delle altre prove.");
    }
}
