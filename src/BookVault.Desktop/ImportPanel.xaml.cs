using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using BookVault.Application;
using Microsoft.Win32;

namespace BookVault.Desktop;

internal record ImportViewModel(HistoricalRow[] Rows, CheckResult[] Checks)
{
    public object Details => Rows.Select(r => new { r.Origin, r.Status, r.Detail, r.Source, r.Notes }).ToArray();
}
public partial class ImportPanel : UserControl
{
    readonly IImports imports;
    readonly Guid company;
    Dictionary<string, Mapping> profiles = [];
    CancellationTokenSource? running;
    string path = "";
    Preview? preview;
    public ImportPanel(IImports imports, Guid company)
    {
        InitializeComponent();
        this.imports = imports;
        this.company = company;
        MapType.ItemsSource = Enum.GetNames<Kind>();
        MapDate.ItemsSource = new[] { "yyyy-MM-dd", "M/d/yyyy", "d/M/yyyy", "Excel1900" };
        MapDate.Text = "yyyy-MM-dd";
        Loaded += async (_, _) => await Run(Refresh);
        Unloaded += (_, _) => running?.Cancel();
    }
    async Task Refresh()
    {
        History.ItemsSource = await imports.History(company);
        profiles = await imports.Profiles(company);
        Profiles.ItemsSource = profiles.Keys;
    }
    async Task Run(Func<Task> work)
    {
        if (running != null) return;
        running = new();
        Options.IsEnabled = Commit.IsEnabled = false;
        Stop.Visibility = Visibility.Visible;
        Bar.Value = 0;
        try { await work(); }
        catch (OperationCanceledException) { Message.Text = "Cancelled. Check history before retrying."; }
        catch (InvalidDataException e) { Message.Text = e.Message; }
        catch { Message.Text = "Unable to complete. Check access, mapping, file structure and history."; }
        finally
        {
            running.Dispose(); running = null;
            Stop.Visibility = Visibility.Collapsed;
            Options.IsEnabled = true;
            Commit.IsEnabled = preview?.Ready == true;
        }
    }
    Mapping Read() => new(MapSheet.Text, MapType.Text, MapCurrency.Text, MapDate.Text, MapDecimal.Text,
        MapEncoding.Text, Columns.Text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Select(s => s.Split('=', 2, StringSplitOptions.TrimEntries)).ToDictionary(a => a[0], a => a[1]), int.Parse(MapHeader.Text));
    void Choose(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Historical files|*.csv;*.xlsx;*.iif;*.qbo;*.ofx" };
        if (dialog.ShowDialog() != true) return;
        path = dialog.FileName;
        FileLabel.Text = Path.GetFileName(path);
        MapSheet.ItemsSource = null; MapSheet.Text = "";
        preview = null; Commit.IsEnabled = false; DataContext = null; Message.Text = "";
    }
    void LoadProfile(object sender, RoutedEventArgs e)
    {
        if (!profiles.TryGetValue(Profiles.Text, out var m)) return;
        MapSheet.Text = m.Sheet; MapType.Text = m.Type; MapCurrency.Text = m.Currency;
        MapDate.Text = m.DateFormat; MapDecimal.Text = m.Separator; MapEncoding.Text = m.Encoding;
        MapHeader.Text = m.Header.ToString();
        Columns.Text = string.Join(Environment.NewLine, (m.Columns ?? []).Select(x => $"{x.Key}={x.Value}"));
        preview = null; Commit.IsEnabled = false; Message.Text = "Profile loaded. Preview again.";
    }
    async void SaveProfile(object sender, RoutedEventArgs e) => await Run(async () =>
    {
        await imports.Save(company, Profiles.Text, Read()); await Refresh(); Message.Text = "Profile saved.";
    });
    async void Inspect(object sender, RoutedEventArgs e) => await Run(async () =>
    {
        preview = null; DataContext = null; Repeated.IsChecked = false;
        Message.Text = "Checking file…";
        var p = await imports.Inspect(company, path, Read(), running!.Token);
        var sheet = MapSheet.Text; MapSheet.ItemsSource = p.Sheets; MapSheet.Text = sheet;
        preview = p; DataContext = new ImportViewModel(p.Rows, p.Checks);
        Message.Text = (p.Rows.Length == 0 ? "Select a worksheet and preview again" : p.Summary) + " · " + string.Join(", ", p.Sheets);
    });
    void ShowAvailability(object sender, DependencyPropertyChangedEventArgs e) => ((Button)sender).Opacity = (bool)e.NewValue ? 1 : 0.55;
    void Cancel(object sender, RoutedEventArgs e) => running?.Cancel();
    async void Confirm(object sender, RoutedEventArgs e) => await Run(async () =>
    {
        if (preview == null || JsonSerializer.Serialize(Read()) != JsonSerializer.Serialize(preview.Profile))
            throw new InvalidDataException("Preview the current mapping first.");
        var p = preview; preview = null;
        var id = await imports.Confirm(path, p, Repeated.IsChecked == true, new Progress<int>(n => Bar.Value = n), running!.Token);
        Message.Text = $"Committed {p.Rows.Length} records · {id}";
        await Refresh();
    });
    async void Review(object sender, RoutedEventArgs e) => await Run(async () =>
    {
        if (History.SelectedItem is not Receipt receipt) return;
        preview = null;
        DataContext = new ImportViewModel(await imports.Records(company, receipt.Id), JsonSerializer.Deserialize<CheckResult[]>(receipt.Report)!);
        Message.Text = receipt.Summary;
    });
}
