using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace SimBoost.App;

/// <summary>Solo aspetto: semafori, luci che scorrono e passaggi tra le pagine.</summary>
public partial class MainWindow
{
    private bool _still, _driving, _moving;
    private bool? _lightsForReal;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    // Barra del titolo scura. Documentato da Windows 11; dove non vale, la chiamata non fa nulla.
    private static void DarkTitleBar(nint window)
    {
        const int useImmersiveDarkMode = 20;
        var on = 1;
        _ = DwmSetWindowAttribute(window, useImmersiveDarkMode, ref on, sizeof(int));
    }

    // Nessun movimento mentre si guida, con la finestra non in vista o con le animazioni di Windows spente.
    private bool CanMove => !_still && !_driving && IsVisible && IsActive && WindowState != WindowState.Minimized
        && SystemParameters.ClientAreaAnimation;

    private void WatchMotion()
    {
        Activated += (_, _) => UpdateMotion();
        Deactivated += (_, _) => UpdateMotion();
        IsVisibleChanged += (_, _) => UpdateMotion();
        StateChanged += (_, _) => UpdateMotion();
    }

    private void UpdateMotion()
    {
        var move = CanMove && Tabs.SelectedItem == SessionTab;
        if (move == _moving) return;
        _moving = move;
        foreach (var (trail, seconds, from) in new[] { (TrailLeft, 2.4, 0.0), (TrailRight, 1.8, 60.0) })
        {
            trail.Opacity = move ? 0.7 : 0;
            var flow = move ? new DoubleAnimation(from, from == 0 ? 60 : 0, TimeSpan.FromSeconds(seconds)) { RepeatBehavior = RepeatBehavior.Forever } : null;
            // 30 fotogrammi al secondo bastano e costano la metà.
            if (flow is not null) Timeline.SetDesiredFrameRate(flow, 30);
            trail.BeginAnimation(Shape.StrokeDashOffsetProperty, flow);
        }
    }

    // Tre luci in simulazione, tutte e cinque quando le modifiche sono vere.
    private void ShowLights()
    {
        if (_lightsForReal == _config.RealMode) return;
        _lightsForReal = _config.RealMode;
        Canvas[] lamps = [Lamp0, Lamp1, Lamp2, Lamp3, Lamp4];
        for (var i = 0; i < lamps.Length; i++)
        {
            var on = _config.RealMode || i < 3 ? 1.0 : 0;
            lamps[i].BeginAnimation(OpacityProperty, null);
            lamps[i].Opacity = on;
            if (on == 1 && CanMove)
                lamps[i].BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))
                {
                    BeginTime = TimeSpan.FromMilliseconds(220 * i),
                    FillBehavior = FillBehavior.Stop,
                });
        }
    }

    private void ShowSession(bool active)
    {
        _driving = active;
        SessionText.Text = active ? "Via.\nBuona guida." : "In griglia,\nmotori spenti.";
        HeroText.Text = active
            ? "Gioco in corso. Alla chiusura SimBoost rimette tutto com'era."
            : "Avvia il simulatore. SimBoost prepara il PC e quando chiudi rimette tutto com'era.";
        UpdateMotion();
    }

    private void Tabs_Changed(object sender, SelectionChangedEventArgs e)
    {
        // Anche gli elenchi dentro le pagine mandano questo evento.
        if (e.OriginalSource != Tabs || !IsInitialized || Stage is null) return;
        Stage.Visibility = Tabs.SelectedItem == SessionTab ? Visibility.Visible : Visibility.Hidden;
        if (CanMove && Tabs.SelectedContent is UIElement page)
            page.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200)) { FillBehavior = FillBehavior.Stop });
        UpdateMotion();
    }

    /// <summary>Apre una pagina, anche se sta dentro una sezione.</summary>
    private void Go(TabItem page)
    {
        if (page.Parent is TabControl sub && sub != Tabs)
        {
            sub.SelectedItem = page;
            page = (TabItem)sub.Parent;
        }
        Tabs.SelectedItem = page;
    }
}
