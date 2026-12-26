using System.Globalization;
using System.Text;
using System.Text.Json;

namespace SimBoost.Core;

public sealed record Metrics(
    int Frames, double AverageFps, double Low1Fps, double Low01Fps, double FrameTimeMs,
    double? GpuBusyMs, double? DisplayLatencyMs, double? InputLatencyMs);

public sealed record Run(char Side, Metrics Metrics, DateTime When, string Setup, string? Csv = null);

public enum Verdict { TooFew, NotProven, Better, Worse, Different }

public sealed record MetricResult(string Name, double A, double SpreadA, double B, double SpreadB, Verdict Verdict);

/// <summary>Il CSV di PresentMon: una riga per fotogramma, colonne cercate per nome.</summary>
public static class FrameCsv
{
    public static bool IsProcessName(string name) =>
        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && name.Length > 4
        && name.IndexOfAny(['\\', '/', ':', '"', '*', '?', '<', '>', '|']) < 0;

    public static Metrics? Analyze(string csv)
    {
        if (Read(csv) is not var (header, rows, frame)) return null;
        int Column(params string[] names) => Find(header, names);
        var gpu = Column("MsGPUBusy", "GPUBusy");
        var display = Column("DisplayLatency", "MsUntilDisplayed");
        var input = Column("MsAllInputToPhotonLatency", "AllInputToPhotonLatency");

        var times = rows.Select(c => Value(c, frame)!.Value).OrderDescending().ToList();
        double Low(double share) => 1000 / times.Take(Math.Max(1, (int)Math.Ceiling(times.Count * share - 1e-9))).Average();
        double? Mean(int column) => rows.Select(c => Value(c, column)).Where(v => v is not null).Average();

        return new(times.Count, 1000 * times.Count / times.Sum(), Low(0.01), Low(0.001), times.Average(),
            Mean(gpu), Mean(display), Mean(input));
    }

    /// <summary>Frametime nell'ordine di gioco, ridotti per il grafico: di ogni gruppo resta il più lento.</summary>
    public static IReadOnlyList<double> Series(string csv, int points)
    {
        if (Read(csv) is not var (_, rows, frame)) return [];
        var times = rows.Select(c => Value(c, frame)!.Value).ToArray();
        if (times.Length <= points) return times;
        return Enumerable.Range(0, points)
            .Select(i => times[(i * times.Length / points)..((i + 1) * times.Length / points)].Max()).ToArray();
    }

    private static int Find(string[] header, params string[] names) => Array.FindIndex(header,
        h => names.Contains(h.Trim('"', '\uFEFF'), StringComparer.OrdinalIgnoreCase));

    private static double? Value(string[] cells, int column) =>
        column >= 0 && double.TryParse(cells[column], NumberStyles.Float, CultureInfo.InvariantCulture, out var v)
        && double.IsFinite(v) ? v : null;

    private static (string[] Header, List<string[]> Rows, int Frame)? Read(string csv)
    {
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length < 2) return null;
        var header = lines[0].Split(',');
        var frame = Find(header, "MsBetweenPresents", "FrameTime");
        if (frame < 0) return null;
        var chain = Find(header, "SwapChainAddress");

        // Un gioco può avere più superfici (menu, overlay): conta quella con più fotogrammi.
        var rows = lines.Skip(1).Select(l => l.Split(','))
            .Where(c => c.Length == header.Length && Value(c, frame) > 0)
            .GroupBy(c => chain >= 0 ? c[chain] : "")
            .MaxBy(g => g.Count())?.ToList();
        return rows is null ? null : (header, rows, frame);
    }
}

/// <summary>Confronto tra due configurazioni, con prove alternate per non premiare chi gira a PC freddo.</summary>
public sealed class Comparison
{
    private const string Order = "ABBAAB";
    public const int RunsPerSide = 3;
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>Eseguibile misurato: prove di giochi diversi non si mescolano.</summary>
    public string Game { get; set; } = "";

    public List<Run> Runs { get; set; } = [];

    public char NextSide => Runs.Count < Order.Length ? Order[Runs.Count] : Runs.Count % 2 == 0 ? 'A' : 'B';

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    public static Comparison FromJson(string json)
    {
        try
        {
            var result = JsonSerializer.Deserialize<Comparison>(json, Options);
            if (result?.Runs is { } runs && runs.All(r => r is { Metrics: not null })) return result;
        }
        catch (JsonException) { }
        throw new InvalidDataException("Misure illeggibili.");
    }

    public IReadOnlyList<MetricResult> Results()
    {
        (string Name, Func<Metrics, double?> Get, bool? HigherIsBetter)[] metrics =
        [
            ("FPS medi", m => m.AverageFps, true),
            ("1% low (FPS)", m => m.Low1Fps, true),
            ("0.1% low (FPS)", m => m.Low01Fps, true),
            ("Frametime medio (ms)", m => m.FrameTimeMs, false),
            ("GPU busy (ms)", m => m.GpuBusyMs, null),
            ("Latenza di visualizzazione (ms)", m => m.DisplayLatencyMs, false),
            ("Latenza da mouse/tastiera (ms)", m => m.InputLatencyMs, false),
        ];

        var results = new List<MetricResult>();
        foreach (var (name, get, higher) in metrics)
        {
            double[] Side(char side) => Runs.Where(r => r.Side == side).Select(r => get(r.Metrics)).OfType<double>().ToArray();
            var (a, b) = (Side('A'), Side('B'));
            if (a.Length == 0 || b.Length == 0) continue;
            results.Add(new(name, a.Average(), Spread(a), b.Average(), Spread(b), Judge(a, b, higher)));
        }
        return results;
    }

    private static double Spread(double[] v) =>
        v.Length < 2 ? 0 : Math.Sqrt(v.Sum(x => Math.Pow(x - v.Average(), 2)) / (v.Length - 1));

    // Test t di Welch, 95%: sotto la soglia la differenza è indistinguibile dal rumore.
    private static Verdict Judge(double[] a, double[] b, bool? higherIsBetter)
    {
        if (a.Length < RunsPerSide || b.Length < RunsPerSide) return Verdict.TooFew;
        var difference = b.Average() - a.Average();
        var va = Math.Pow(Spread(a), 2) / a.Length;
        var vb = Math.Pow(Spread(b), 2) / b.Length;
        if (Math.Abs(difference) < 1e-9) return Verdict.NotProven;
        if (va + vb > 0)
        {
            var freedom = Math.Pow(va + vb, 2) / (va * va / (a.Length - 1) + vb * vb / (b.Length - 1));
            double[] critical = [12.71, 4.30, 3.18, 2.78, 2.57, 2.45, 2.36, 2.31, 2.26, 2.23];
            var limit = critical[Math.Clamp((int)freedom, 1, critical.Length) - 1];
            if (Math.Abs(difference) / Math.Sqrt(va + vb) < limit) return Verdict.NotProven;
        }
        return higherIsBetter is not { } higher ? Verdict.Different
            : difference > 0 == higher ? Verdict.Better : Verdict.Worse;
    }

    /// <summary>Il risultato in una frase, dagli FPS e dal frametime.</summary>
    public string Headline()
    {
        if (Runs.Count == 0) return "Nessuna prova ancora.";
        var verdicts = Results().Take(4).Select(r => r.Verdict).ToList();
        if (verdicts.Count == 0 || verdicts.Contains(Verdict.TooFew)) return "Servono altre prove.";
        return (verdicts.Contains(Verdict.Better), verdicts.Contains(Verdict.Worse)) switch
        {
            (true, false) => "B va meglio di A.",
            (false, true) => "B va peggio di A.",
            (true, true) => "Risultato misto.",
            _ => "Nessun miglioramento dimostrato.",
        };
    }

    public IReadOnlyList<string> Warnings()
    {
        var warnings = new[] { 'A', 'B' }
            .Where(side => Runs.Where(r => r.Side == side).Select(r => r.Setup).Distinct().Count() > 1)
            .Select(side => $"Le opzioni di SimBoost sono cambiate tra le prove del lato {side}: il confronto non è valido.")
            .ToList();
        if (Runs.Any(r => r.Metrics.Frames < 1000))
            warnings.Add("Qualche prova ha meno di 1000 fotogrammi: lo 0.1% low è poco affidabile.");
        return warnings;
    }

    public string Summary()
    {
        var text = new StringBuilder();
        text.AppendLine($"Prove: {Runs.Count(r => r.Side == 'A')} per A, {Runs.Count(r => r.Side == 'B')} per B.");
        foreach (var r in Results())
            text.AppendLine($"{r.Name}: A {r.A:F1} ± {r.SpreadA:F1} | B {r.B:F1} ± {r.SpreadB:F1} -> {r.Verdict switch
            {
                Verdict.TooFew => $"servono almeno {RunsPerSide} prove per lato",
                Verdict.Better => "B meglio di A",
                Verdict.Worse => "B peggio di A",
                Verdict.Different => "diverso",
                _ => "nessun miglioramento dimostrato",
            }}");
        foreach (var warning in Warnings()) text.AppendLine($"Attenzione: {warning}");
        text.AppendLine("SimBoost non misura il ritardo reale tra volante e schermo.");
        text.AppendLine("Con così poche prove e più valori insieme, un singolo \"meglio\" può essere un caso: ripeti il confronto.");
        return text.ToString();
    }
}
