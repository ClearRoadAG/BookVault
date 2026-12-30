using System.ComponentModel;
using BookVault.Application;


namespace BookVault.Desktop;

public record PageViewModel(string Title, string Icon, string Description);
public sealed record DashboardViewModel() : PageViewModel("Dashboard", "\uE80F",
    "This is a new BookVault installation. No company is open.");
public sealed record SettingsViewModel() : PageViewModel("Settings", "\uE713",
    "Manage preferences for this Windows profile.");

public sealed class NavigationService : INotifyPropertyChanged
{
    public IReadOnlyList<PageViewModel> Pages { get; } = Array.AsReadOnly<PageViewModel>(
    [
        new DashboardViewModel(),
        new("Customers", "\uE716", "Customer profiles and contact details."),
        new("Vendors", "\uE821", "Supplier profiles and contact details."),
        new("Sales", "\uE8A1", "Sales invoices and customer payments."),
        new("Purchases", "\uE7BF", "Purchase orders and vendor bills."),
        new("Banking", "\uE8C7", "Bank accounts and reconciliation."),
        new("Accounting", "\uE8F1", "Chart of accounts and journal entries."),
        new("Inventory", "\uE7B8", "Items and stock movements."),
        new("Reports", "\uE9D2", "Financial statements and business reports."),
        new("Data Import", "\uE8B5", "Import records from external files."),
        new SettingsViewModel()
    ]);

    public event PropertyChangedEventHandler? PropertyChanged;
    public PageViewModel Current
    {
        get;
        set
        {
            if (value is null || ReferenceEquals(field, value)) return;
            if (!Pages.Any(page => ReferenceEquals(page, value)))
                throw new ArgumentException("Unknown page.");
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Current)));
        }
    }

    public NavigationService(PreferenceService preferences)
    {
        Current = Pages.Single(page => page.Title == preferences.Current.StartPage.ToString());
    }

    public void OpenSettings() => Current = Pages.OfType<SettingsViewModel>().Single();
}
