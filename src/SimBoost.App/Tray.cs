using Forms = System.Windows.Forms;

namespace SimBoost.App;

/// <summary>Icona vicino all'orologio. Nessuna notifica: solo il menu.</summary>
public sealed class Tray : IDisposable
{
    private readonly Forms.NotifyIcon _icon;

    public Tray(Action open, Action restore, Action exit)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Apri SimBoost", null, (_, _) => open());
        menu.Items.Add("Ripristina tutto", null, (_, _) => restore());
        menu.Items.Add("Esci (ripristina)", null, (_, _) => exit());
        _icon = new()
        {
            Icon = LoadIcon(),
            Text = "SimBoost",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => open();
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    // La misura giusta per la barra: ridurre quella grande la renderebbe sfocata.
    private static System.Drawing.Icon LoadIcon()
    {
        using var stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/simboost.ico")).Stream;
        return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
    }
}
