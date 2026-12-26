using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using SimBoost.Core;

namespace SimBoost.App;

public sealed record FindingView(Finding Finding)
{
    public string Title => Finding.Title;
    public string Detail => Finding.Detail;
    public string? Open => Finding.Open;
    public Visibility OpenVisibility => Open is null ? Visibility.Collapsed : Visibility.Visible;
    public string Mark => Label(Finding.Status);
    public string Symbol => Finding.Status switch { FindingStatus.Ok => "✓", FindingStatus.Warning => "!", _ => "•" };
    public Brush Colour => (Brush)Application.Current.FindResource(Finding.Status switch
    {
        FindingStatus.Ok => "Ok",
        FindingStatus.Warning => "Warn",
        _ => "Muted",
    });

    public static string Label(FindingStatus status) => status switch
    {
        FindingStatus.Ok => "A posto",
        FindingStatus.Warning => "Attenzione",
        _ => "A mano",
    };
}

public sealed record TutorialView(Tutorial Tutorial, bool Done)
{
    public string Title => Tutorial.Title;
    public string Header => $"{(Done ? "✓ " : "")}{Tutorial.Title}  {new string('★', Tutorial.Stars)}  ({Tutorial.Section})";
    public string Body => Tutorial.Body;
    public string? Open => Tutorial.Open;
    public string? Source => Tutorial.Source;
    public Visibility OpenVisibility => Open is null ? Visibility.Collapsed : Visibility.Visible;
    public Visibility SourceVisibility => Source is null ? Visibility.Collapsed : Visibility.Visible;
}

/// <summary>Raggio pari a metà altezza: con un numero fisso grande WPF disegnerebbe un ovale.</summary>
public sealed class HalfHeight : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) =>
        new CornerRadius((double)value / 2);

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed record NumberView(string Name, string B, string A, string Note);

public sealed record RunCell(string Side, string Label, Brush Colour, Brush Fill);

public static class Links
{
    /// <summary>Apre solo le pagine di impostazioni consentite.</summary>
    public static void Open(string? address)
    {
        if (address is null || !SafeLinks.CanOpen(address)) return;
        Start(address == "control:powercfg.cpl"
            ? new(Path.Combine(Environment.SystemDirectory, "control.exe"), "powercfg.cpl")
            : new(address) { UseShellExecute = true });
    }

    public static void Start(ProcessStartInfo info)
    {
        try { Process.Start(info); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show("Non riesco ad aprire la pagina: " + e.Message, "SimBoost");
        }
    }
}
