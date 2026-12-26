namespace SimBoost.Core;

public enum FindingStatus { Ok, Warning, Manual }

public sealed record Finding(string Title, FindingStatus Status, string Detail, string? Open = null);

/// <summary>Mostra e spiega: non cambia nulla. Ciò che non si legge in modo affidabile è "a mano".</summary>
public static class Diagnostics
{
    public static IReadOnlyList<Finding> Run(HardwareProfile profile, string? chipsetVersion)
    {
        var list = new List<Finding>();

        var slow = profile.Monitors.Where(m => m.MaxRefreshHz > m.RefreshHz).ToList();
        list.Add(profile.Monitors.Count == 0
            ? new("Frequenza del monitor", FindingStatus.Manual, "Nessun monitor letto.", "ms-settings:display-advanced")
            : new("Frequenza del monitor", slow.Count > 0 ? FindingStatus.Warning : FindingStatus.Ok,
                slow.Count > 0
                    ? string.Join(" ", slow.Select(m => $"{m.Name}: {m.RefreshHz} Hz, può arrivare a {m.MaxRefreshHz} Hz."))
                    : "Al massimo alla risoluzione attuale.",
                "ms-settings:display-advanced"));

        var below = profile.Ram.Where(r => r.ConfiguredMhz < r.RatedMhz).ToList();
        var known = profile.Ram.Any(r => r is { ConfiguredMhz: not null, RatedMhz: not null });
        list.Add(new("Velocità della RAM",
            !known ? FindingStatus.Manual : below.Count > 0 ? FindingStatus.Warning : FindingStatus.Ok,
            !known ? "Non letta: guarda Gestione attività > Prestazioni > Memoria."
            : below.Count > 0 ? $"Attuale {below[0].ConfiguredMhz} MT/s, dichiarata {below[0].RatedMhz}. Controlla XMP/EXPO (vedi Tutorial)."
            : "Alla velocità dichiarata dal modulo. Il profilo XMP/EXPO va comunque controllato a mano."));

        list.Add(new("VRR, V-SYNC e limite FPS", FindingStatus.Manual,
            "VRR attivo, V-SYNC attivo nel pannello del driver e spento nel gioco, limite FPS almeno 3 sotto il refresh (con Reflex può essere automatico)."));
        foreach (var gpu in profile.Gpus)
            list.Add(new($"Funzioni di {gpu.Name}", FindingStatus.Manual, gpu.Vendor switch
            {
                GpuVendor.Nvidia => "Reflex e DLSS si attivano nelle opzioni del gioco, se li offre.",
                GpuVendor.Amd => "Anti-Lag in AMD Software; FSR nelle opzioni del gioco.",
                GpuVendor.Intel => "XeSS nelle opzioni del gioco, se lo offre.",
                _ => "Produttore non riconosciuto.",
            }));
        list.Add(new("Modalità gioco", FindingStatus.Manual, "Di norma attiva.", "ms-settings:gaming-gamemode"));
        list.Add(new("Pianificazione GPU (HAGS)", FindingStatus.Manual, "Guarda se l'opzione è attiva; misura prima di decidere.", "ms-settings:display-advancedgraphics"));
        list.Add(new("Ottimizzazioni per giochi in finestra", FindingStatus.Manual,
            profile.WindowsBuild >= 22000 ? "Utili in finestra o senza bordi." : "Esistono solo su Windows 11.",
            profile.WindowsBuild >= 22000 ? "ms-settings:display-advancedgraphics" : null));
        list.Add(new("Registrazione in background", FindingStatus.Manual, "Spegnila se non salvi replay con Windows.", "ms-settings:gaming-gamedvr"));
        list.Add(new("Driver video", profile.Gpus.Any(g => g.DriverVersion is not null) ? FindingStatus.Ok : FindingStatus.Manual,
            string.Join("; ", profile.Gpus.Select(g => $"{g.Name}: {g.DriverVersion ?? "non letto"}")) + ". SimBoost non controlla se ce n'è uno più nuovo."));
        list.Add(new("Driver chipset", chipsetVersion is null ? FindingStatus.Manual : FindingStatus.Ok,
            chipsetVersion ?? "Non trovato tra i programmi installati: controlla sul sito della scheda madre o del PC."));
        list.Add(new("Resizable BAR", FindingStatus.Manual, "Si legge nel pannello del driver o nel BIOS."));
        list.Add(new("Volante su porta USB diretta", FindingStatus.Manual, "Meglio una porta del PC, senza hub."));
        list.Add(new("Temperature", FindingStatus.Manual, "Non leggibili senza driver kernel, che SimBoost non usa."));
        return list;
    }
}

public sealed record SystemFlags(bool? RebootRequired, bool? UpdateInstalling, bool? AntivirusScanning);

public static class ActivityCheck
{
    private const long BusyIo = 2_000_000;   // byte al secondo
    private const double BusyCpu = 3;        // percento del totale

    public static IReadOnlyList<Finding> Run(SystemFlags flags, IReadOnlyList<ProcessRow> rows)
    {
        bool Busy(params string[] names) => rows.Any(r => names.Contains(r.Process.Name, StringComparer.OrdinalIgnoreCase)
            && r.Usage is { } u && (u.CpuPercent >= BusyCpu || u.DiskBytesPerSecond >= BusyIo));

        Finding Flag(string title, bool? value, string yes, string no, string page) => new(title,
            value switch { true => FindingStatus.Warning, false => FindingStatus.Ok, null => FindingStatus.Manual },
            value switch { true => yes, false => no, null => "Non rilevabile: controlla a mano." }, page);

        Finding Activity(string title, bool busy, string yes, string? page = null) =>
            new(title, busy ? FindingStatus.Warning : FindingStatus.Ok, busy ? yes : "Nessuna attività intensa in questo momento.", page);

        var updating = flags.UpdateInstalling == true || Busy("TiWorker.exe", "TrustedInstaller.exe", "MoUsoCoreWorker.exe")
            ? true : flags.UpdateInstalling;

        return
        [
            Flag("Riavvio in sospeso", flags.RebootRequired, "Riavvia prima di giocare.", "Nessun riavvio richiesto.", "ms-settings:windowsupdate"),
            Flag("Aggiornamenti di Windows", updating, "Sembra che sia in corso un'installazione: aspetta che finisca.",
                "Nessuna installazione rilevata.", "ms-settings:windowsupdate"),
            Flag("Scansione antivirus", flags.AntivirusScanning, "Defender sembra in scansione: aspetta che finisca.",
                "Nessuna scansione di Defender rilevata.", "ms-settings:windowsdefender"),
            Activity("Steam", Busy("steam.exe"), "Steam sta usando molto il disco: forse sta scaricando.", "steam://open/settings"),
            Activity("Sincronizzazione cloud", Busy("OneDrive.exe", "Dropbox.exe", "GoogleDriveFS.exe"), "Un programma cloud sta lavorando: mettilo in pausa."),
            Activity("Indicizzazione", Busy("SearchIndexer.exe"), "Windows Search sta indicizzando: aspetta qualche minuto."),
            new("Ottimizzazione recapito", FindingStatus.Manual, "Controlla se sta scaricando.", "ms-settings:delivery-optimization-activity"),
        ];
    }
}

/// <summary>Somma chi ha usato CPU e dati mentre giocavi. Le letture sono quelle che il ciclo fa già.</summary>
public sealed class SessionMonitor
{
    private sealed class Total
    {
        public double CpuSeconds;
        public long Bytes;
        public Category Category;
        public HashSet<int> Pids = [];
    }

    private readonly Dictionary<string, Total> _totals = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<(int, DateTime), ProcessInfo> _previous = [];

    public void Add(IReadOnlyList<ProcessInfo> processes, IReadOnlyDictionary<int, Classification> classes, IReadOnlyCollection<int> gamePids)
    {
        foreach (var now in processes)
        {
            if (gamePids.Contains(now.Pid) || !_previous.TryGetValue((now.Pid, now.Started), out var then)) continue;
            if (!_totals.TryGetValue(now.Name, out var total)) _totals[now.Name] = total = new();
            total.CpuSeconds += Math.Max(0, (now.CpuTime - then.CpuTime).TotalSeconds);
            total.Bytes += Math.Max(0, now.IoBytes - then.IoBytes);
            total.Category = classes.GetValueOrDefault(now.Pid)?.Category ?? Category.LeaveAlone;
            total.Pids.Add(now.Pid);
        }
        _previous = processes.DistinctBy(p => (p.Pid, p.Started)).ToDictionary(p => (p.Pid, p.Started));
    }

    public IReadOnlyList<string> Report(IReadOnlyDictionary<int, IReadOnlyList<string>> services, long networkBytes)
    {
        var lines = new List<string> { $"Traffico di rete ricevuto da tutto il PC: {networkBytes >> 20} MB (per programma non è misurabile)." };
        var noisy = _totals.Where(t => t.Value.CpuSeconds >= 5 || t.Value.Bytes >= 100 << 20)
            .OrderByDescending(t => t.Value.CpuSeconds + t.Value.Bytes / 1e8).Take(8).ToList();
        if (noisy.Count == 0) lines.Add("Nessun programma ha disturbato in modo rilevante.");
        foreach (var (name, total) in noisy)
        {
            var hosted = total.Pids.SelectMany(p => services.GetValueOrDefault(p) ?? []).Distinct().ToList();
            var advice = total.Category switch
            {
                Category.Slow => "è nella categoria Rallenta: con le modifiche attive viene rallentato.",
                Category.LeaveAlone => "se non ti serve, chiudilo prima della gara.",
                _ => "è protetto: se succede spesso, controlla la scheda Diagnosi.",
            };
            lines.Add($"{name}: {total.CpuSeconds:F0} s di CPU, {total.Bytes >> 20} MB letti o scritti"
                + (hosted.Count > 0 ? $" (servizi: {string.Join(", ", hosted)})" : "") + $" - {advice}");
        }
        return lines;
    }
}
