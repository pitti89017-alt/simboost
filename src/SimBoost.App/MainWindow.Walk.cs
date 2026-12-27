using System.Windows;
using System.Windows.Controls;
using SimBoost.Core;
using SimBoost.Windows;

namespace SimBoost.App;

/// <summary>Il tutorial a passi: si apre da solo al primo avvio e resta nel menu.</summary>
public partial class MainWindow
{
    private void LoadWalk()
    {
        StepList.ItemsSource = Walkthrough.Steps.Select((s, i) => $"{i + 1}.  {s.Title}").ToList();
        StepList.SelectedIndex = 0;
    }

    private void Step_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (StepList.SelectedIndex < 0) return;
        var index = StepList.SelectedIndex;
        var step = Walkthrough.Steps[index];
        var last = index == Walkthrough.Steps.Count - 1;
        StepCount.Text = $"Passo {index + 1} di {Walkthrough.Steps.Count}";
        StepTitle.Text = step.Title;
        StepText.Text = step.Text;
        OpenPageButton.Content = $"Apri {step.Page}";
        OpenPageButton.Visibility = step.Page is null ? Visibility.Collapsed : Visibility.Visible;
        ChecklistButton.Visibility = last ? Visibility.Visible : Visibility.Collapsed;
        BackButton.IsEnabled = index > 0;
        NextButton.Content = last ? "Inizia" : "Avanti";
        SkipButton.Visibility = last || _config.FirstRunDone ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Back_Click(object sender, RoutedEventArgs e) => StepList.SelectedIndex = Walkthrough.Clamp(StepList.SelectedIndex - 1);

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        if (StepList.SelectedIndex == Walkthrough.Steps.Count - 1) FinishWalk();
        else StepList.SelectedIndex = Walkthrough.Clamp(StepList.SelectedIndex + 1);
    }

    private void Skip_Click(object sender, RoutedEventArgs e) => FinishWalk();

    // Visto una volta, non si apre più da solo.
    private void FinishWalk()
    {
        _config.FirstRunDone = true;
        Try(() => ConfigStore.Save(_config, ConfigStore.DefaultPath));
        StepList.SelectedIndex = 0;
        Go(SessionTab);
    }

    // Il menu si apre sulla pagina nominata nel passo; il tutorial resta dov'era.
    private void OpenPage_Click(object sender, RoutedEventArgs e)
    {
        var page = Walkthrough.Steps[StepList.SelectedIndex].Page;
        if (Tabs.Items.Cast<TabItem>().FirstOrDefault(t => (string)t.Header == page) is { } tab) Go(tab);
    }
}
