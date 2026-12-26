using SimBoost.Core;

namespace SimBoost.Core.Tests;

sealed class FakeFiles : Dictionary<string, string>, IFileReader
{
    public FakeFiles() : base(StringComparer.OrdinalIgnoreCase) { }

    public string? ReadText(string path) => TryGetValue(path, out var text) ? text : null;

    public IEnumerable<string> List(string directory, string prefix, string suffix) =>
        Keys.Where(k => k.StartsWith(directory + "\\" + prefix, StringComparison.OrdinalIgnoreCase)
                        && k.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
}

static class Proc
{
    public static ProcessInfo At(int pid, string path, string? publisher = null, int parent = 0,
        int start = 0, double cpuSeconds = 0, long io = 0) =>
        new(pid, parent, path[(path.LastIndexOf('\\') + 1)..], path, publisher,
            DateTime.UnixEpoch.AddSeconds(start), TimeSpan.FromSeconds(cpuSeconds), 0, io);

    public static ProcessInfo NoPath(int pid, string name) =>
        new(pid, 0, name, null, null, DateTime.UnixEpoch, TimeSpan.Zero, 0, 0);
}

static class Fake
{
    public static HardwareProfile Profile(FormFactor form, GpuVendor gpu, bool onBattery = false, int build = 26100) =>
        new()
        {
            WindowsBuild = build,
            FormFactor = form,
            OnBattery = onBattery,
            Cpu = new("CPU finta", 8, 16, null, null, 1),
            Gpus = [new("GPU finta", gpu, "1.0")],
            Monitors = [new("A", 2560, 1440, 144, 165), new("B", 1920, 1080, 60, 60)],
        };
}

sealed class FakeSettings : ISettingAdapter
{
    private readonly Dictionary<string, string> _values = [];
    public Action? OnWrite;
    public int Writes;

    public string this[SettingTarget t]
    {
        get => _values[t.Kind + t.Id];
        set => _values[t.Kind + t.Id] = value;
    }

    public string? Read(SettingTarget t) => _values.GetValueOrDefault(t.Kind + t.Id);

    public void Write(SettingTarget t, string value)
    {
        OnWrite?.Invoke();
        Writes++;
        this[t] = value;
    }
}

sealed class FakeProcesses : Dictionary<int, ProcessIdentity>, IProcessTable
{
    public void Add(ProcessIdentity p) => this[p.Pid] = p;
    public ProcessIdentity? Find(int pid) => this.GetValueOrDefault(pid);
}

sealed class FakeTrigger : IRestoreTrigger
{
    public bool Registered;
    public void Register() => Registered = true;
    public void Remove() => Registered = false;
}
