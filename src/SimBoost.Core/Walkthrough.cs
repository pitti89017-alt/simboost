namespace SimBoost.Core;

/// <summary>Un passo del tutorial. Page è il nome della pagina del menu da aprire, se ce n'è una.</summary>
public sealed record WalkStep(string Title, string Text, string? Page = null);

/// <summary>Come funziona SimBoost, spiegato al primo avvio.</summary>
public static class Walkthrough
{
    public static IReadOnlyList<WalkStep> Steps { get; } =
    [
        new("Cosa fa SimBoost",
            "Quando avvii il simulatore, SimBoost prepara il PC: dà più spazio al gioco e rallenta i programmi in background. "
            + "Quando chiudi il gioco rimette tutto com'era.\n\nI guadagni di solito sono piccoli. SimBoost non invia nessun dato."),
        new("Prova il ripristino",
            "All'inizio SimBoost è in Simulazione: scrive cosa farebbe, ma non cambia nulla.\n\n"
            + "In Partenza premi \"Prova il ripristino\": le modifiche sono finte. Poi premi \"Ripristina tutto\" e controlla che torni tutto com'era.",
            "Partenza"),
        new("Fai riconoscere il gioco",
            "Avvia il tuo simulatore. In Giochi, sotto \"In esecuzione adesso\", seleziona il gioco e premi \"Conferma eseguibile selezionato\".\n\n"
            + "Se non compare, premi \"Aggiungi gioco a mano\" e scegli la sua cartella.",
            "Giochi"),
        new("Scegli cosa deve fare",
            "In Partenza ci sono gli interruttori: programmi in background, priorità al gioco, prestazioni elevate e USB sempre sveglia.\n\n"
            + "Puoi dare a ogni gioco le sue scelte. Accendi una funzione alla volta.",
            "Partenza"),
        new("Accendi le modifiche vere",
            "In alto a destra scegli \"Attivo\". Ctrl+Alt+R rimette tutto com'era in qualsiasi momento, anche durante il gioco.\n\n"
            + "Se il gioco ha un anti-cheat, fai la prima prova offline.",
            "Partenza"),
        new("Controlla se serve davvero",
            "In Misura fai tre prove senza SimBoost e tre con. Il riquadro in alto dice cosa fare ogni volta, e Ctrl+Alt+M avvia la prova.\n\n"
            + "Tieni acceso solo ciò che dà una differenza.",
            "Misura"),
        new("Mentre guidi",
            "Riducendo la finestra resta solo l'icona vicino all'orologio. Chiudendola, SimBoost esce e ripristina. "
            + "Durante il gioco non mostra nulla sopra lo schermo e non manda notifiche.\n\n"
            + "In fondo a Partenza puoi farlo avviare con Windows e scegliere se si aggiorna da solo."),
    ];

    public static int Clamp(int step) => Math.Clamp(step, 0, Steps.Count - 1);
}
