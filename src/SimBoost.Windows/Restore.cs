using System.Runtime.Versioning;
using Microsoft.Win32;
using SimBoost.Core;

namespace SimBoost.Windows;

/// <summary>Voce RunOnce dell'utente: non richiede amministratore ed è separata dall'avvio automatico.</summary>
[SupportedOSPlatform("windows")]
public sealed class RunOnceTrigger(string value) : IRestoreTrigger
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\RunOnce";

    public void Register()
    {
        using var key = Registry.CurrentUser.CreateSubKey(Key);
        key.SetValue(value, RestoreCommand.Build(Environment.ProcessPath!));
    }

    public void Remove()
    {
        using var key = Registry.CurrentUser.OpenSubKey(Key, writable: true);
        key?.DeleteValue(value, throwOnMissingValue: false);
    }
}

[SupportedOSPlatform("windows")]
public sealed class WindowsProcessTable : IProcessTable
{
    public ProcessIdentity? Find(int pid) => Wmi.Query(
        $"SELECT ExecutablePath, CreationDate FROM Win32_Process WHERE ProcessId = {pid}",
        o => o.Text("ExecutablePath") is { } path && o.Text("CreationDate") is { } date
            ? new ProcessIdentity(pid, System.Management.ManagementDateTimeConverter.ToDateTime(date), path)
            : null).FirstOrDefault();
}

/// <summary>Sessione di prova con impostazioni finte.</summary>
[SupportedOSPlatform("windows")]
public sealed class RestoreService
{
    public static readonly IReadOnlyList<(SettingTarget Target, string Name, string Before, string During)> Demo =
    [
        (new(SimulatedSystem.Kind, "piano"), "Piano energetico", "Bilanciato", "Prestazioni elevate"),
        (new(SimulatedSystem.Kind, "usb"), "Sospensione selettiva USB", "Attivata", "Disattivata"),
        (new(SimulatedSystem.Kind, "browser"), "Priorità di un browser", "Normale", "Sotto il normale"),
    ];

    internal static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SimBoost");

    private readonly SimulatedSystem _system = new(
        Path.Combine(Folder, "simulazione", "stato.json"), Demo.ToDictionary(d => d.Target, d => d.Before));

    public RestoreService() => Changes = new(
        new JournalStore(Path.Combine(Folder, "simulazione", "journal.json")),
        new Dictionary<string, ISettingAdapter> { [SimulatedSystem.Kind] = _system },
        new WindowsProcessTable(), new RunOnceTrigger("SimBoostRestoreDemo"));

    public ChangeManager Changes { get; }

    public string? Current(SettingTarget target) => _system.Read(target);

    public static string Name(SettingTarget target) =>
        Demo.FirstOrDefault(d => d.Target == target).Name ?? target.Id;

    public IReadOnlyList<string> StartDemo() => Log(Demo
        .Select(d => $"{d.Name}: {Describe(Changes.Apply(d.Target, d.During))}").ToList());

    public IReadOnlyList<string> RestoreAll()
    {
        var lines = Changes.RestoreAll().Select(r => $"{Name(r.Target)}: {Describe(r.Result)} {r.Detail}".TrimEnd()).ToList();
        if (Changes.Warning is { } warning) lines.Add(warning);
        return Log(lines);
    }

    private static string Describe(ApplyResult result) => result switch
    {
        ApplyResult.Applied => "modificato",
        ApplyResult.AlreadySet => "era già così",
        ApplyResult.TargetGone => "non c'è più",
        ApplyResult.Skipped => "lasciato com'è",
        ApplyResult.ChangedByOthers => "cambiato da altri, non lo tocco",
        _ => "modifica non riuscita",
    };

    private static string Describe(RestoreResult result) => result switch
    {
        RestoreResult.Restored => "ripristinato",
        RestoreResult.Unchanged => "era già al valore originale",
        RestoreResult.TargetGone => "non c'è più, niente da fare",
        RestoreResult.ChangedByOthers => "cambiato da altri, non lo tocco",
        _ => "ripristino non riuscito, riproverò",
    };

    // Registro delle azioni. Se non si può scrivere, il ripristino resta valido.
    internal static IReadOnlyList<string> Log(IReadOnlyList<string> lines)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.AppendAllLines(Path.Combine(Folder, "registro.log"),
                lines.Select(l => $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {l}"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return lines;
    }
}
