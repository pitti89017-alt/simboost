using System.Text;

namespace SimBoost.Core;

public sealed record ProcessRow(ProcessInfo Process, Classification Classification, Usage? Usage);

public static class Report
{
    private const string Manual = "da controllare a mano";

    public static string Hardware(HardwareProfile p)
    {
        var text = new StringBuilder();
        text.AppendLine($"Sistema: {WindowsVersion.Name(p.WindowsBuild)} (build {p.WindowsBuild})");
        text.AppendLine($"Tipo di PC: {p.FormFactor switch { FormFactor.Laptop => "portatile", FormFactor.Desktop => "fisso", _ => Manual }}");
        if (p.FormFactor == FormFactor.Laptop)
            text.AppendLine($"Alimentazione: {p.OnBattery switch { true => "batteria", false => "corrente", null => Manual }}");

        if (p.Cpu is { } cpu)
        {
            text.AppendLine($"CPU: {cpu.Name} - {cpu.Cores} core, {cpu.Threads} thread");
            text.AppendLine(cpu.PerformanceCores is null
                ? "Core P/E: non presenti o non rilevati"
                : $"Core P/E: {cpu.PerformanceCores} P, {cpu.EfficiencyCores} E");
            text.AppendLine($"CCD: {cpu.Ccds?.ToString() ?? Manual}");
        }
        else text.AppendLine($"CPU: {Manual}");

        foreach (var gpu in p.Gpus) text.AppendLine($"GPU: {gpu.Name}, driver {gpu.DriverVersion ?? Manual}");
        if (p.Gpus.Count == 0) text.AppendLine($"GPU: {Manual}");

        foreach (var ram in p.Ram)
            text.AppendLine($"RAM: {ram.CapacityBytes >> 30} GB, attuale {ram.ConfiguredMhz?.ToString() ?? "?"} MT/s, dichiarata {ram.RatedMhz?.ToString() ?? "?"} MT/s");
        if (p.Ram.Count == 0) text.AppendLine($"RAM: {Manual}");
        text.AppendLine($"XMP/EXPO: {Manual}");

        foreach (var disk in p.Disks) text.AppendLine($"Disco: {disk.Name}, {disk.Type}, {disk.SizeBytes / 1_000_000_000} GB");
        foreach (var m in p.Monitors)
            text.AppendLine($"Monitor: {m.Name} {m.Width}x{m.Height} a {m.RefreshHz} Hz, massimo {m.MaxRefreshHz?.ToString() ?? "?"} Hz");
        text.AppendLine($"VRR: {Manual}");
        text.AppendLine($"Reflex nel gioco: {Manual}");
        text.AppendLine($"VR: {p.VrRuntime ?? "nessun runtime rilevato"}");
        text.AppendLine($"Periferiche USB: {(p.UsbDevices.Count == 0 ? Manual : string.Join("; ", p.UsbDevices))}");

        text.AppendLine().AppendLine("Funzioni:");
        foreach (var f in Compatibility.Evaluate(p))
            text.AppendLine($"- {f.Name}: {(f.Available ? "disponibile" : "non disponibile")}. {f.Reason}");
        foreach (var problem in p.Problems) text.AppendLine($"Non letto: {problem}");
        return text.ToString();
    }

    public static string Build(
        HardwareProfile profile, IReadOnlyList<GameInstall> games, IReadOnlyList<ProcessRow> processes, string userProfile)
    {
        var text = new StringBuilder("SimBoost - report (sola lettura)\n\n").Append(Hardware(profile));
        text.AppendLine().AppendLine($"Giochi trovati: {games.Count}");
        foreach (var game in games) text.AppendLine($"- {game.Name} [{game.Source}] {game.InstallDir}");
        text.AppendLine().AppendLine($"Processi: {processes.Count}");
        foreach (var group in processes.GroupBy(r => r.Classification.Category).OrderBy(g => g.Key))
        {
            text.AppendLine($"{Label(group.Key)} ({group.Count()}):");
            // Per i processi di Windows basta il conteggio: il report resta corto.
            foreach (var row in group.Where(_ => group.Key != Category.Untouchable))
                text.AppendLine($"- {row.Process.Name} ({row.Process.Publisher ?? "editore non letto"})");
        }
        return WinPath.HideUser(text.ToString(), userProfile);
    }

    public static string Label(Category category) => category switch
    {
        Category.Untouchable => "Intoccabile",
        Category.Slow => "Rallenta",
        _ => "Lascia stare",
    };
}
