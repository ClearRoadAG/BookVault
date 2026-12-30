using System.Windows;
using BookVault.Application;
using System.Windows.Threading;

namespace BookVault.Desktop;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly IdentityPanel panel = new();
    private readonly IdentityViewModel identity;
    private bool activity, checking;
    private ShellViewModel Shell => (ShellViewModel)DataContext;
    public async Task StartAsync(IDatabase db, bool recover = false)
    {
        if (recover)
        {
            Gate.Content = new RecoveryPanel(db, Shell);
            return;
        }
        panel.Database = db;
        panel.Shell = Shell;
        books=db as IBooks; imports=db as IImports;
        sales=db as IReferenceSales;
        await Shell.InitializeAsync(db);
        try
        {
            await identity.Refresh();
            await panel.Render();
            Display(false);
            if (IsVisible) timer.Start();
        }
        catch { Workspace.Visibility = Visibility.Collapsed; Gate.Content = Shell.DatabaseStatus + " · Restart to retry."; }
    }
    private IReferenceSales? sales;
    private IImports? imports;
    private IBooks? books;
    private void RefreshImports()
    {
        var page=Shell.Navigation.Current;
        if(Workspace.Visibility==Visibility.Visible && books!=null && identity.Can("transactions.view") && identity.Can("reports.view") &&
            identity.Can("customers.view") && identity.Can("vendors.view") &&
            page.Title is "Customers" or "Vendors" or "Sales" or "Purchases" or "Accounting" or "Reports")
        {
            StandardPage.Visibility=Visibility.Collapsed;
            var stack=new System.Windows.Controls.StackPanel();
            stack.Children.Add(new BooksPanel(books,identity.Company,page,ContextLabel.Text));
            if(page.Title=="Sales" && sales!=null)
                stack.Children.Add(new SalesPanel(sales,identity.Company,identity.Can("company.manage"),identity.Can("transactions.create")));
            ImportHost.Content=stack;
            return;
        }
        if (Workspace.Visibility == Visibility.Visible && Shell.Navigation.Current.Title == "Sales" &&
            sales != null && identity.Can("transactions.view"))
        {
            StandardPage.Visibility = Visibility.Collapsed;
            ImportHost.Content = new SalesPanel(sales, identity.Company, identity.Can("company.manage"), identity.Can("transactions.create"));
            return;
        }
        var show=Workspace.Visibility==Visibility.Visible && Shell.Navigation.Current.Title=="Data Import";
        StandardPage.Visibility=show?Visibility.Collapsed:Visibility.Visible;
        ImportHost.Content=!show?null:imports!=null && identity.Can("imports.manage")
            ?new ImportPanel(imports,identity.Company):"Import permission required.";
    }
    private void Display(bool workspace)
    {
        var s = identity.Session;
        ContextLabel.Text = s?.Companies.FirstOrDefault(c => c.Id == s.Company)?.Name;
        Profile.Content = "Account · " + s?.Display;
        Profile.ToolTip = s?.Display;
        Workspace.Visibility = workspace ? Visibility.Visible : Visibility.Collapsed;
        RefreshImports();
        Gate.Content = workspace ? null : panel;
        Gate.Visibility = workspace ? Visibility.Collapsed : Visibility.Visible;
        if (!workspace && s == null) Shell.Navigation.Current = Shell.Navigation.Pages[0];
    }
    private async void OpenProfile(object sender, RoutedEventArgs e)
    {
        if (checking) return;
        checking = true;
        try { await identity.Refresh(true); await panel.Render(); Display(false); }
        catch { Lock(); }
        finally { checking = false; }
    }
    private void Lock()
    {
        timer.Stop(); Workspace.Visibility = Visibility.Collapsed;
        Gate.Visibility = Visibility.Visible; Gate.Content = "Unable to verify access. Restart BookVault.";
    }
    private async void Tick(object? sender, EventArgs e)
    {
        if (checking || panel.Busy || identity.Session == null) return;
        checking = true;
        try
        {
            var previous = identity.Session;
            var active = activity; activity = false;
            await identity.Refresh(active);
            if (panel.Busy) return;
            if (identity.Session is not { } s || s.Company != previous.Company ||
                !s.Permissions.SequenceEqual(previous.Permissions))
            {
                await panel.Render();
                Display(false);
            }
        }
        catch { Lock(); }
        finally { checking = false; }
    }
    public MainWindow(ShellViewModel model, IdentityViewModel identity)
    {
        InitializeComponent();
        this.identity = identity;
        panel.DataContext = identity;
        panel.ShowShell += Display;
        timer.Tick += Tick;
        Closed += (_, _) => timer.Stop();
        PreviewKeyDown += (_, _) => activity = true;
        PreviewMouseDown += (_, _) => activity = true;
        PreviewMouseWheel += (_, _) => activity = true;
        DataContext = model;
        model.Navigation.PropertyChanged+=(_,_)=>RefreshImports();
        void ApplyTheme()
        {
            var file = model.Dark ? "Dark.xaml" : "Light.xaml";
            Resources.MergedDictionaries.Clear();
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/BookVault.Desktop;component/" + file, UriKind.Relative) });
        }
        ApplyTheme();
        model.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(model.Dark)) ApplyTheme();
        };
    }
}
