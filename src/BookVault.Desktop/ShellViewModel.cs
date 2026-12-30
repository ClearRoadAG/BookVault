using BookVault.Application;
using BookVault.Domain;
using Microsoft.Extensions.Logging;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;

namespace BookVault.Desktop;

public sealed class ShellViewModel(NavigationService navigation, PreferenceService preferences,
    Workspace workspace, ILogger<ShellViewModel> logger) : INotifyPropertyChanged
{
    public NavigationService Navigation => navigation;
    public string Company => workspace.CompanyName ?? "No company open";
    public string Version => $"BookVault   •   Version {typeof(App).Assembly.GetName().Version?.ToString(3)}";
    public ICommand Settings { get; } = new SettingsCommand(navigation);
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Status { get; private set; } = "Changes are saved automatically.";

    public string DatabaseStatus { get; private set; } = "Checking database…";

    public async Task InitializeAsync(IDatabase database)
    {
        try
        {
            var health = await database.InitializeAsync();
            DatabaseStatus = $"Database ready · {health.Companies} companies";
            logger.LogInformation(new EventId(7), "Database ready");
        }
        catch (StorageException error)
        {
            DatabaseStatus = "Database unavailable. " + error.Message;
            logger.LogError(new EventId(8), "Database unavailable");
        }
        catch (Exception)
        {
            DatabaseStatus = "Database unavailable. Check file access and version, then restart.";
            logger.LogError(new EventId(8), "Database unavailable");
        }
        PropertyChanged?.Invoke(this, new(nameof(DatabaseStatus)));
    }

    public async Task<bool> RestoreAsync(IDatabase database, string file, string confirmedHash)
    {
        bool restored = false;
        try
        {
            var health = await database.RestoreAsync(file, confirmedHash);
            DatabaseStatus = $"Database ready · {health.Companies} companies";
            restored = true;
        }
        catch (StorageException)
        {
            DatabaseStatus = "Restore failed. Keep the original and backup. Check database status before continuing.";
            logger.LogError(new EventId(8), "Restore failed");
        }
        PropertyChanged?.Invoke(this, new(nameof(DatabaseStatus)));
        return restored;
    }

    internal void MaintenanceEvent(bool recovery, bool success)
    {
        if (success)
            logger.LogInformation(new EventId(recovery ? 11 : 9), "Maintenance completed");
        else
            logger.LogError(new EventId(recovery ? 12 : 10), "Maintenance unconfirmed");
    }

    public bool Dark
    {
        get => preferences.Current.Theme == Theme.Dark;
        set => Save(preferences.Current with { Theme = value ? Theme.Dark : Theme.Light });
    }

    public bool StartInSettings
    {
        get => preferences.Current.StartPage == StartPage.Settings;
        set => Save(preferences.Current with { StartPage = value ? StartPage.Settings : StartPage.Dashboard });
    }

    private void Save(Preferences next)
    {
        try
        {
            preferences.Update(next);
            Status = "Preferences saved.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(new EventId(2), "Preferences unavailable");
            Status = "Could not save changes. Check profile access.";
        }
        foreach (var name in new[] { nameof(Dark), nameof(StartInSettings), nameof(Status) })
            PropertyChanged?.Invoke(this, new(name));
    }

    private sealed class SettingsCommand(NavigationService service) : ICommand
    {
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => service.OpenSettings();
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}
