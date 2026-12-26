using System.Runtime.Versioning;
using SimBoost.Core;

namespace SimBoost.Windows;

/// <summary>Il sistema vero. Modifica qualcosa solo se la configurazione ha realMode acceso.</summary>
[SupportedOSPlatform("windows")]
public sealed class LiveService
{
    private readonly string _windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    public LiveService()
    {
        Changes = new(
            new JournalStore(Path.Combine(RestoreService.Folder, "journal.json")),
            new Dictionary<string, ISettingAdapter>
            {
                ["priority"] = new PriorityAdapter(),
                ["ecoqos"] = new EcoQosAdapter(),
                ["powerplan"] = new PowerPlanAdapter(),
                ["usb"] = new UsbSuspendAdapter(),
            },
            new WindowsProcessTable(), new RunOnceTrigger("SimBoostRestore"));
        Session = new(Changes, ProcessRules.Default, _windows, new SessionTracker(TimeSpan.FromSeconds(15)));
    }

    public ChangeManager Changes { get; }
    public SessionController Session { get; }

    public IReadOnlyList<string> Tick(IReadOnlyList<GameInstall> games, AppConfig config) => RestoreService.Log(
        Session.Tick(ProcessProbe.Snapshot(_windows), games, config, Power.State, DateTime.UtcNow));

    public IReadOnlyList<string> RestoreNow() => RestoreService.Log(Session.RestoreNow());
    public IReadOnlyList<string> Stop() => RestoreService.Log(Session.Stop());
    public IReadOnlyList<string> Reset() => RestoreService.Log(Session.Reset());
}
